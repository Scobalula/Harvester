using System.Text;

namespace Harvester;

internal sealed class SevenZipHeader
{
    private const byte AllDefined    = 1;
    private const byte NotExternal   = 0;
    private const byte LzmaCoderInfo = 0x23;

    private static readonly byte[] LzmaMethod = [0x03, 0x01, 0x01];

    private readonly MemoryStream _data = new();
    private readonly BinaryWriter _writer;

    private SevenZipHeader()
    {
        _writer = new BinaryWriter(_data);
    }

    public static byte[] Create(IReadOnlyList<SevenZipEntry> entries, IReadOnlyList<SevenZipBlock> blocks)
    {
        var header = new SevenZipHeader();
        header.Write(SevenZipProperty.Header);
        header.Write(SevenZipProperty.MainStreamsInfo);
        header.WritePackInfo(blocks);
        header.WriteUnpackInfo(blocks);
        header.WriteSubStreamsInfo(blocks);
        header.Write(SevenZipProperty.End);
        header.WriteFilesInfo(entries);
        header.Write(SevenZipProperty.End);
        return header._data.ToArray();
    }

    private void WritePackInfo(IReadOnlyList<SevenZipBlock> blocks)
    {
        Write(SevenZipProperty.PackInfo);
        WriteNumber(0);
        WriteNumber(blocks.Count);
        Write(SevenZipProperty.Size);
        foreach (var block in blocks)
        {
            WriteNumber(block.PackedLength);
        }

        Write(SevenZipProperty.End);
    }

    private void WriteUnpackInfo(IReadOnlyList<SevenZipBlock> blocks)
    {
        Write(SevenZipProperty.UnpackInfo);
        Write(SevenZipProperty.Folder);
        WriteNumber(blocks.Count);
        _writer.Write(NotExternal);
        foreach (var block in blocks)
        {
            WriteNumber(1);
            _writer.Write(LzmaCoderInfo);
            _writer.Write(LzmaMethod);
            WriteNumber(block.Properties.Length);
            _writer.Write(block.Properties);
        }

        Write(SevenZipProperty.CodersUnpackSize);
        foreach (var block in blocks)
        {
            WriteNumber(block.Length);
        }

        Write(SevenZipProperty.End);
    }

    private void WriteSubStreamsInfo(IReadOnlyList<SevenZipBlock> blocks)
    {
        Write(SevenZipProperty.SubStreamsInfo);
        Write(SevenZipProperty.UnpackStreams);
        foreach (var block in blocks)
        {
            WriteNumber(block.Entries.Count);
        }

        Write(SevenZipProperty.Size);
        foreach (var entry in blocks.SelectMany(block => block.Entries.SkipLast(1)))
        {
            WriteNumber(entry.Length);
        }

        Write(SevenZipProperty.Checksum);
        _writer.Write(AllDefined);
        foreach (var entry in blocks.SelectMany(block => block.Entries))
        {
            _writer.Write(entry.Checksum);
        }

        Write(SevenZipProperty.End);
    }

    private void WriteFilesInfo(IReadOnlyList<SevenZipEntry> entries)
    {
        Write(SevenZipProperty.FilesInfo);
        WriteNumber(entries.Count);

        bool[] empty = entries.Select(entry => entry.Length == 0).ToArray();
        if (empty.Contains(true))
        {
            WriteBits(SevenZipProperty.EmptyStream, empty);
            WriteBits(SevenZipProperty.EmptyFile, empty.Where(value => value).ToArray());
        }

        byte[] names = Encoding.Unicode.GetBytes(string.Concat(entries.Select(entry => entry.Name + '\0')));
        Write(SevenZipProperty.Names);
        WriteNumber(names.Length + 1);
        _writer.Write(NotExternal);
        _writer.Write(names);

        Write(SevenZipProperty.LastWriteTime);
        WriteNumber((entries.Count * sizeof(long)) + 2);
        _writer.Write(AllDefined);
        _writer.Write(NotExternal);
        foreach (var entry in entries)
        {
            _writer.Write(entry.LastWriteTime.ToFileTimeUtc());
        }

        Write(SevenZipProperty.End);
    }

    private void WriteBits(SevenZipProperty property, bool[] values)
    {
        byte[] bits = new byte[(values.Length + 7) / 8];
        for (int i = 0; i < values.Length; i++)
        {
            if (values[i])
            {
                bits[i / 8] |= (byte)(0x80 >> (i % 8));
            }
        }

        Write(property);
        WriteNumber(bits.Length);
        _writer.Write(bits);
    }

    private void Write(SevenZipProperty property)
    {
        _writer.Write((byte)property);
    }

    private void WriteNumber(long value)
    {
        int extraBytes = 0;
        while (extraBytes < 8 && value >> (7 + (7 * extraBytes)) != 0)
        {
            extraBytes++;
        }

        int prefix = 0xFF00 >> extraBytes;
        long high  = extraBytes < 8 ? value >> (8 * extraBytes) : 0;
        _writer.Write((byte)(prefix | (int)high));
        for (int i = 0; i < extraBytes; i++)
        {
            _writer.Write((byte)(value >> (8 * i)));
        }
    }
}
