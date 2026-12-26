using System.Buffers.Binary;
using System.Security.Cryptography;
using Harvester.Gdt;
using Harvester.Stock;

namespace Harvester.Catalogue;

internal sealed class CatalogueWriter(string sdk)
{
    private readonly Dictionary<UInt128, UInt128> _records = [];
    private readonly List<GdtDefinition> _definitions = [];

    public async Task AddAsync(string path, long size, byte[] hash, Func<Task<byte[]>> download)
    {
        path = path.Replace('\\', '/');
        if (Path.IsPathRooted(path) || path.Split('/').Contains("..") || hash.Length != 20)
        {
            throw new InvalidDataException($"Invalid manifest entry {path}.");
        }

        Add(StockIndex.FileKey(path), hash);

        if (!path.EndsWith(".gdt", StringComparison.OrdinalIgnoreCase) || size == 0)
        {
            return;
        }

        string local = Path.Combine(sdk, path);
        byte[] bytes = File.Exists(local) && new FileInfo(local).Length == size ? File.ReadAllBytes(local) : [];
        if (!SHA1.HashData(bytes).AsSpan().SequenceEqual(hash))
        {
            bytes = await download();
            if (bytes.LongLength != size || !SHA1.HashData(bytes).AsSpan().SequenceEqual(hash))
            {
                throw new InvalidDataException($"Steam content mismatch for {path}.");
            }
        }

        using var reader = new StreamReader(new MemoryStream(bytes));
        _definitions.AddRange(GdtDefinition.Parse(reader.ReadToEnd(), path));
    }

    public void Write(Stream destination)
    {
        var names = _definitions.DistinctBy(item => new { item.Name, item.Derived, item.Target }).ToLookup(item => item.Name, StringComparer.OrdinalIgnoreCase);
        foreach (var definition in _definitions)
        {
            var root = definition;
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            while (root.Derived && seen.Add(root.Target))
            {
                var parents = names[root.Target];
                if (parents.Count() != 1)
                {
                    break;
                }

                root = parents.First();
            }

            string? type = root.Derived ? null : Path.GetFileNameWithoutExtension(root.Target);
            Add(StockIndex.DefinitionKey(definition.Name, type), Convert.FromHexString(definition.Fingerprint));
        }

        destination.Write(StockIndex.Signature);
        Span<byte> record = stackalloc byte[32];
        foreach (var (key, fingerprint) in _records.OrderBy(pair => pair.Key))
        {
            BinaryPrimitives.WriteUInt128LittleEndian(record, key);
            BinaryPrimitives.WriteUInt128LittleEndian(record[16..], fingerprint);
            destination.Write(record);
        }
    }

    private void Add(UInt128 key, ReadOnlySpan<byte> hash)
    {
        UInt128 fingerprint = BinaryPrimitives.ReadUInt128LittleEndian(hash);
        if (!_records.TryAdd(key, fingerprint) && _records[key] != fingerprint)
        {
            _records[key] = 0;
        }
    }
}
