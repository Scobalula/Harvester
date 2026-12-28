using SharpCompress.Compressors.LZMA;

namespace Harvester;

internal sealed class SevenZipWriter
{
    private const int BufferSize          = 1048576;
    private const int DictionarySize      = 67108864;
    private const int WordSize            = 273;
    private const int ParallelBlocks      = 2;
    private const int SignatureHeaderSize = 32;
    private const long BlockSize          = 268435456;

    private static readonly byte[] Signature = [0x37, 0x7A, 0xBC, 0xAF, 0x27, 0x1C, 0x00, 0x04];

    private readonly string _output;
    private readonly IReadOnlyList<SevenZipEntry> _entries;
    private readonly IProgress<int> _progress;
    private readonly long _total;
    private long _read;

    public SevenZipWriter(string output, IEnumerable<SevenZipEntry> entries, IProgress<int> progress)
    {
        _output   = output;
        _entries  = entries.OrderBy(entry => Path.GetExtension(entry.Name), StringComparer.OrdinalIgnoreCase).ThenBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase).ToList();
        _progress = progress;
        _total    = _entries.Sum(entry => entry.Length);
    }

    public void Write(CancellationToken cancellationToken)
    {
        var blocks  = CreateBlocks();
        var options = new ParallelOptions { CancellationToken = cancellationToken, MaxDegreeOfParallelism = ParallelBlocks };
        try
        {
            Parallel.ForEachAsync(blocks, options, (block, blockCancellation) =>
            {
                Compress(block, blockCancellation);
                return ValueTask.CompletedTask;
            }).GetAwaiter().GetResult();

            Join(blocks, cancellationToken);
        }
        finally
        {
            foreach (var block in blocks)
            {
                File.Delete(block.Path);
            }
        }
    }

    private List<SevenZipBlock> CreateBlocks()
    {
        var blocks  = new List<SevenZipBlock>();
        long length = BlockSize;
        foreach (var entry in _entries.Where(entry => entry.Length > 0))
        {
            if (length >= BlockSize)
            {
                blocks.Add(new SevenZipBlock($"{_output}{blocks.Count}"));
                length = 0;
            }

            blocks[^1].Entries.Add(entry);
            length += entry.Length;
        }

        return blocks;
    }

    private void Compress(SevenZipBlock block, CancellationToken cancellationToken)
    {
        byte[] buffer = new byte[BufferSize];

        using var target = File.Create(block.Path);
        using (var encoder = LzmaStream.Create(new LzmaEncoderProperties(false, DictionarySize, WordSize), false, target))
        {
            block.Properties = encoder.Properties;
            foreach (var entry in block.Entries)
            {
                var checksum = new Crc32();
                long length  = 0;

                using var source = File.OpenRead(entry.Path);
                for (int read = source.Read(buffer); read > 0; read = source.Read(buffer))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    encoder.Write(buffer, 0, read);
                    checksum.Append(buffer.AsSpan(0, read));
                    length += read;
                    _progress.Report((int)(Interlocked.Add(ref _read, read) * 100 / _total));
                }

                if (length != entry.Length)
                {
                    throw new IOException($"'{entry.Path}' changed while the pack was being built.");
                }

                entry.Checksum = checksum.Value;
            }
        }

        block.PackedLength = new FileInfo(block.Path).Length;
    }

    private void Join(IReadOnlyList<SevenZipBlock> blocks, CancellationToken cancellationToken)
    {
        using var target = File.Create(_output);
        target.Position  = SignatureHeaderSize;
        foreach (var block in blocks)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var source = File.OpenRead(block.Path);
            source.CopyTo(target, BufferSize);
        }

        long headerOffset = target.Position - SignatureHeaderSize;
        byte[] header     = SevenZipHeader.Create(_entries, blocks);
        target.Write(header);

        using var start  = new MemoryStream();
        using var writer = new BinaryWriter(start);
        writer.Write(headerOffset);
        writer.Write((long)header.Length);
        writer.Write(Crc32.Compute(header));

        target.Position = 0;
        target.Write(Signature);
        target.Write(BitConverter.GetBytes(Crc32.Compute(start.ToArray())));
        target.Write(start.ToArray());
    }
}
