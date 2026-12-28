namespace Harvester;

internal sealed class SevenZipEntry(string path, string name)
{
    public string Path { get; } = path;

    public string Name { get; } = name;

    public long Length { get; } = new FileInfo(path).Length;

    public DateTime LastWriteTime { get; } = File.GetLastWriteTimeUtc(path);

    public uint Checksum { get; set; }
}
