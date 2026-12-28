namespace Harvester;

internal sealed class Crc32
{
    private static readonly uint[] Table = CreateTable();

    private uint _value = uint.MaxValue;

    public uint Value => ~_value;

    public static uint Compute(ReadOnlySpan<byte> data)
    {
        var checksum = new Crc32();
        checksum.Append(data);
        return checksum.Value;
    }

    public void Append(ReadOnlySpan<byte> data)
    {
        foreach (byte value in data)
        {
            _value = Table[(byte)(_value ^ value)] ^ (_value >> 8);
        }
    }

    private static uint[] CreateTable()
    {
        var table = new uint[256];
        for (uint i = 0; i < table.Length; i++)
        {
            uint value = i;
            for (int bit = 0; bit < 8; bit++)
            {
                value = (value & 1) == 1 ? 0xEDB88320 ^ (value >> 1) : value >> 1;
            }

            table[i] = value;
        }

        return table;
    }
}
