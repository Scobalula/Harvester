namespace Harvester;

internal sealed class SevenZipBlock(string path)
{
    public string Path { get; } = path;

    public List<SevenZipEntry> Entries { get; } = [];

    public long Length => Entries.Sum(entry => entry.Length);

    public long PackedLength { get; set; }

    public byte[] Properties { get; set; } = [];
}
