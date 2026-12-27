using System.Formats.Tar;
using System.IO.Compression;

namespace Harvester;

/// <summary>
/// Builds a pack folder into one compressed file.
/// </summary>
public sealed class PackageBuilder
{
    private const int CompressionLevel = 15;
    private const int WindowSize       = 27;

    /// <summary>
    /// Gets the full path of the pack folder.
    /// </summary>
    public string PackDirectory { get; }

    /// <summary>
    /// Gets the path of the package.json that describes the pack.
    /// </summary>
    public string InfoPath => Path.Combine(PackDirectory, "package.json");

    /// <summary>
    /// Gets the path the package is written to.
    /// </summary>
    public string OutputPath => PackDirectory + ".harvest";

    /// <summary>
    /// Sets the pack folder to build. Files next to its folders describe the pack, such as a readme.
    /// </summary>
    /// <param name="directory">The pack folder.</param>
    public PackageBuilder(string directory)
    {
        PackDirectory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        if (!Directory.Exists(PackDirectory))
        {
            throw new DirectoryNotFoundException($"The pack '{PackDirectory}' does not exist.");
        }

        if (Path.GetFileName(PackDirectory).Length == 0 || File.Exists(Path.Combine(PackDirectory, "gdtdb", "gdt.db")))
        {
            throw new ArgumentException($"'{PackDirectory}' is not a pack. Export one first.");
        }
    }

    /// <summary>
    /// Writes the package, replacing an earlier build. Adds a package.json named after the folder if there is none.
    /// </summary>
    /// <returns>The information of the package.</returns>
    public PackageInfo Build()
    {
        var options  = new EnumerationOptions { IgnoreInaccessible = false, RecurseSubdirectories = true };
        var contents = Directory.EnumerateDirectories(PackDirectory).SelectMany(folder => Directory.EnumerateFiles(folder, "*", options)).OrderBy(Path.GetExtension, StringComparer.OrdinalIgnoreCase).ThenBy(path => path, StringComparer.OrdinalIgnoreCase).ToList();
        if (contents.Count == 0)
        {
            throw new InvalidDataException($"The pack '{PackDirectory}' has no files in its folders.");
        }

        if (!File.Exists(InfoPath))
        {
            new PackageInfo { Name = Path.GetFileName(PackDirectory) }.Write(InfoPath);
        }

        var info         = PackageInfo.Read(InfoPath);
        var details      = Directory.EnumerateFiles(PackDirectory).Where(path => !path.Equals(InfoPath, StringComparison.OrdinalIgnoreCase)).Order(StringComparer.OrdinalIgnoreCase);
        string temporary = OutputPath + ".tmp";
        try
        {
            Write(temporary, [InfoPath, .. details, .. contents]);
            File.Move(temporary, OutputPath, true);
        }
        finally
        {
            File.Delete(temporary);
        }

        return info;
    }

    private void Write(string output, IEnumerable<string> paths)
    {
        var options = new ZstandardCompressionOptions
        {
            AppendChecksum             = true,
            EnableLongDistanceMatching = true,
            Quality                    = CompressionLevel,
            WindowLog2                 = WindowSize
        };

        using var file       = File.Create(output);
        using var compressor = new ZstandardStream(file, options);
        using var writer     = new TarWriter(compressor);
        foreach (string path in paths)
        {
            using var source = File.OpenRead(path);
            writer.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, Path.GetRelativePath(PackDirectory, path).Replace('\\', '/'))
            {
                DataStream       = source,
                ModificationTime = File.GetLastWriteTimeUtc(path)
            });
        }
    }
}
