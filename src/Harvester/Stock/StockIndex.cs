using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace Harvester.Stock;

internal sealed class StockIndex
{
    private readonly byte[] _records;

    public static ReadOnlySpan<byte> Signature => "HSTOCK01"u8;

    public StockIndex(Stream stream)
    {
        Span<byte> signature = stackalloc byte[Signature.Length];
        stream.ReadExactly(signature);
        long length = stream.Length - stream.Position;
        if (!signature.SequenceEqual(Signature) || length <= 0 || length % 32 != 0)
        {
            throw new InvalidDataException("Invalid stock catalogue.");
        }

        _records = new byte[checked((int)length)];
        stream.ReadExactly(_records);
    }

    public static UInt128 FileKey(string path)
    {
        return Hash("file\0" + path.Replace('\\', '/').ToUpperInvariant());
    }

    public static UInt128 DefinitionKey(string name, string? gdf)
    {
        return Hash($"gdt\0{gdf?.ToUpperInvariant()}\0{name.ToUpperInvariant()}");
    }

    public UInt128? Find(UInt128 key)
    {
        int low  = 0;
        int high = _records.Length / 32 - 1;
        while (low <= high)
        {
            int middle = low + (high - low) / 2;
            var record = _records.AsSpan(middle * 32, 32);
            UInt128 current = BinaryPrimitives.ReadUInt128LittleEndian(record);
            if (current == key)
            {
                return BinaryPrimitives.ReadUInt128LittleEndian(record[16..]);
            }

            if (current < key)
            {
                low = middle + 1;
            }
            else
            {
                high = middle - 1;
            }
        }

        return null;
    }

    private static UInt128 Hash(string value)
    {
        Span<byte> digest = stackalloc byte[32];
        SHA256.HashData(Encoding.UTF8.GetBytes(value), digest);
        return BinaryPrimitives.ReadUInt128LittleEndian(digest);
    }
}
