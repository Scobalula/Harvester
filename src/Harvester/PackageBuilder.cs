using System.IO.Compression;

namespace Harvester;

/// <summary>
/// Builds a pack folder into one archive.
/// </summary>
public sealed class PackageBuilder
{
    private const int BufferSize = 1048576;

    /// <summary>
    /// Gets the full path of the pack folder.
    /// </summary>
    public string PackDirectory { get; }

    /// <summary>
    /// Gets the path of the package.json that describes the pack.
    /// </summary>
    public string InfoPath => Path.Combine(PackDirectory, "package.json");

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
    /// Finds the packs in a folder.
    /// </summary>
    /// <param name="directory">A pack folder, or a folder of packs that were exported separately.</param>
    /// <returns>The builder of each pack.</returns>
    public static IReadOnlyList<PackageBuilder> Find(string directory)
    {
        var pack     = new PackageBuilder(directory);
        var separate = Directory.EnumerateDirectories(pack.PackDirectory).Select(folder => new PackageBuilder(folder)).ToList();
        return separate.Count > 0 && separate.All(builder => File.Exists(builder.InfoPath)) ? separate : [pack];
    }

    /// <summary>
    /// Gets the path the package is written to.
    /// </summary>
    /// <param name="format">The format of the package.</param>
    /// <returns>The full path of the package.</returns>
    public string GetOutputPath(PackageFormat format)
    {
        return PackDirectory + (format == PackageFormat.Zip ? ".zip" : ".7z");
    }

    /// <summary>
    /// Writes the package, replacing an earlier build. Adds a package.json named after the folder if there is none.
    /// </summary>
    /// <param name="format">The format of the package.</param>
    /// <param name="progress">Receives the percentage that is done.</param>
    /// <param name="cancellationToken">Stops the build and keeps an earlier one.</param>
    /// <returns>The information of the package.</returns>
    public PackageInfo Build(PackageFormat format, IProgress<int> progress, CancellationToken cancellationToken)
    {
        var options  = new EnumerationOptions { IgnoreInaccessible = false, RecurseSubdirectories = true };
        var contents = Directory.EnumerateDirectories(PackDirectory).SelectMany(folder => Directory.EnumerateFiles(folder, "*", options)).Order(StringComparer.OrdinalIgnoreCase).ToList();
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
        string output    = GetOutputPath(format);
        string temporary = output + ".tmp";
        try
        {
            string[] paths = [InfoPath, .. details, .. contents];
            if (format == PackageFormat.Zip)
            {
                WriteZip(temporary, paths, progress, cancellationToken);
            }
            else
            {
                new SevenZipWriter(PackDirectory, temporary, progress).Write(paths, cancellationToken);
            }

            File.Move(temporary, output, true);
        }
        finally
        {
            File.Delete(temporary);
        }

        return info;
    }

    internal static bool IsCompressed(string path)
    {
        return Path.GetExtension(path).Equals(".png", StringComparison.OrdinalIgnoreCase);
    }

    private string GetName(string path)
    {
        return Path.GetRelativePath(PackDirectory, path).Replace('\\', '/');
    }

    private void WriteZip(string output, IReadOnlyList<string> paths, IProgress<int> progress, CancellationToken cancellationToken)
    {
        byte[] buffer = new byte[BufferSize];
        long total    = paths.Sum(path => new FileInfo(path).Length);
        long written  = 0;

        using var archive = ZipFile.Open(output, ZipArchiveMode.Create);
        foreach (string path in paths)
        {
            var entry = archive.CreateEntry(GetName(path), IsCompressed(path) ? CompressionLevel.NoCompression : CompressionLevel.SmallestSize);
            var time  = File.GetLastWriteTime(path);
            if (time.Year is >= 1980 and <= 2107)
            {
                entry.LastWriteTime = time;
            }

            using var source = File.OpenRead(path);
            using var target = entry.Open();
            for (int read = source.Read(buffer); read > 0; read = source.Read(buffer))
            {
                cancellationToken.ThrowIfCancellationRequested();
                target.Write(buffer, 0, read);
                written += read;
                progress.Report((int)(written * 100 / total));
            }
        }
    }
}
