using System.Text;
using Harvester.Gdt;
using Harvester.Stock;

namespace Harvester;

/// <summary>
/// Copies the custom content of a resolution into a folder laid out like the SDK.
/// </summary>
public sealed class PackExporter
{
    private readonly string _sdk;
    private readonly StockCatalogue _catalogue;

    /// <summary>
    /// Sets the SDK layout and the snapshot used to leave out shipped content.
    /// </summary>
    /// <param name="sdk">The SDK installation directory.</param>
    /// <param name="catalogue">The catalogue of shipped content.</param>
    public PackExporter(string sdk, StockCatalogue catalogue)
    {
        _sdk       = Path.GetFullPath(sdk);
        _catalogue = catalogue;
    }

    /// <summary>
    /// Checks that a pack can be written to a directory.
    /// </summary>
    /// <param name="directory">A new or empty directory outside the SDK.</param>
    /// <returns>The full path of the directory.</returns>
    public string CheckDirectory(string directory)
    {
        string target = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        if (IsInsideSdk(target))
        {
            throw new ArgumentException($"Export to a directory outside the SDK instead of '{target}'.");
        }

        if (Directory.Exists(target) && Directory.EnumerateFileSystemEntries(target).Any())
        {
            throw new IOException($"The export directory '{target}' is not empty.");
        }

        return target;
    }

    /// <summary>
    /// Copies the GDTs and other files that are custom or modified. Missing files are skipped.
    /// </summary>
    /// <param name="resolution">The resolved assets and files.</param>
    /// <param name="directory">A new or empty directory outside the SDK.</param>
    /// <param name="progress">Receives the percentage that is done.</param>
    /// <param name="cancellationToken">Stops the export and leaves what was written.</param>
    /// <returns>The exported and omitted content.</returns>
    public ExportResult Export(Resolution resolution, string directory, IProgress<int> progress, CancellationToken cancellationToken)
    {
        var pack = Select(resolution, CheckDirectory(directory), cancellationToken);
        Write([pack], progress, cancellationToken);
        return pack;
    }

    /// <summary>
    /// Exports several packs next to each other. GDTs and files used by more than one go to a shared pack instead.
    /// </summary>
    /// <param name="resolutions">The resolved assets and files of each pack by its name.</param>
    /// <param name="directory">A new or empty directory outside the SDK. The shared pack is named after it.</param>
    /// <param name="progress">Receives the percentage that is done.</param>
    /// <param name="cancellationToken">Stops the export and leaves what was written.</param>
    /// <returns>The packs that have content, with the shared pack last.</returns>
    public IReadOnlyList<ExportResult> ExportSeparately(IReadOnlyDictionary<string, Resolution> resolutions, string directory, IProgress<int> progress, CancellationToken cancellationToken)
    {
        string target     = CheckDirectory(directory);
        string sharedName = Path.GetFileName(target) + "_shared";
        if (resolutions.ContainsKey(sharedName))
        {
            throw new ArgumentException($"'{sharedName}' is the name of the shared pack. Export to a directory with another name.");
        }

        var packs  = resolutions.Select(pack => Select(pack.Value, Path.Combine(target, pack.Key), cancellationToken)).ToList();
        var shared = packs.SelectMany(pack => pack.Sources).GroupBy(path => path, StringComparer.OrdinalIgnoreCase).Where(group => group.Count() > 1).Select(group => group.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var separate = packs.Select(pack => Filter([pack], pack.Directory, path => !shared.Contains(path)));
        var written  = separate.Append(Filter(packs, Path.Combine(target, sharedName), shared.Contains)).Where(pack => !pack.IsEmpty).ToList();
        Write(written, progress, cancellationToken);
        foreach (var pack in written)
        {
            new PackageInfo { Name = Path.GetFileName(pack.Directory), Version = "1.0" }.Write(new PackageBuilder(pack.Directory).InfoPath);
        }

        return written;
    }

    private ExportResult Select(Resolution resolution, string directory, CancellationToken cancellationToken)
    {
        var definitions        = new List<GdtSource>();
        var omittedDefinitions = new List<GdtSource>();
        var gdts               = new List<string>();
        foreach (var group in resolution.Definitions.GroupBy(definition => definition.Entry.SourcePath, StringComparer.OrdinalIgnoreCase))
        {
            if (_catalogue.Classify(group.Key) == StockStatus.Custom)
            {
                gdts.Add(group.Key);
                definitions.AddRange(group);
                continue;
            }

            var statuses = group.ToLookup(_catalogue.Classify);
            definitions.AddRange(statuses[StockStatus.Custom]);
            omittedDefinitions.AddRange(statuses[StockStatus.Modified].Concat(statuses[StockStatus.Unknown]));
        }

        var files         = new List<string>();
        var modifiedFiles = new List<string>();
        var omittedFiles  = new List<string>();
        foreach (string path in resolution.Files.Select(file => Path.GetFullPath(file.Path)).Where(File.Exists).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var status = _catalogue.Classify(path);
            if (status == StockStatus.Stock)
            {
                continue;
            }

            if (status == StockStatus.Unknown)
            {
                omittedFiles.Add(path);
                continue;
            }

            files.Add(path);
            if (status == StockStatus.Modified)
            {
                modifiedFiles.Add(path);
            }
        }

        return new ExportResult(directory, definitions, gdts, files, modifiedFiles, omittedDefinitions, omittedFiles);
    }

    private static ExportResult Filter(IReadOnlyList<ExportResult> packs, string directory, Func<string, bool> isIncluded)
    {
        return new ExportResult(directory, FilterDefinitions(pack => pack.Definitions), FilterPaths(pack => pack.Gdts), FilterPaths(pack => pack.Files), FilterPaths(pack => pack.ModifiedFiles), FilterDefinitions(pack => pack.OmittedDefinitions), FilterPaths(pack => pack.OmittedFiles));

        List<GdtSource> FilterDefinitions(Func<ExportResult, IReadOnlyList<GdtSource>> getDefinitions)
        {
            return packs.SelectMany(getDefinitions).Where(definition => isIncluded(definition.Entry.SourcePath)).DistinctBy(definition => definition.Entry.Id).ToList();
        }

        List<string> FilterPaths(Func<ExportResult, IReadOnlyList<string>> getPaths)
        {
            return packs.SelectMany(getPaths).Where(isIncluded).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }
    }

    private void Write(IReadOnlyList<ExportResult> packs, IProgress<int> progress, CancellationToken cancellationToken)
    {
        int total = packs.Sum(pack => pack.Gdts.Count + pack.Files.Count);
        int count = 0;
        foreach (var pack in packs)
        {
            foreach (string path in pack.Gdts.Union(pack.Files, StringComparer.OrdinalIgnoreCase))
            {
                cancellationToken.ThrowIfCancellationRequested();
                string destination = Path.Combine(pack.Directory, Path.GetRelativePath(_sdk, path));
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                File.Copy(path, destination);
                progress.Report(++count * 100 / total);
            }

            var extracted = pack.ExtractedDefinitions;
            if (extracted.Count > 0)
            {
                string gdt = Path.Combine(pack.Directory, "source_data", Path.GetFileName(pack.Directory) + "_extracted.gdt");
                WriteGdt(extracted, gdt);
                File.SetLastWriteTimeUtc(gdt, extracted.Max(definition => File.GetLastWriteTimeUtc(definition.Entry.SourcePath)));
            }
        }
    }

    private bool IsInsideSdk(string path)
    {
        string relative = Path.GetRelativePath(_sdk, path);
        return !Path.IsPathRooted(relative) && relative != ".." && !relative.StartsWith(@"..\", StringComparison.Ordinal);
    }

    private static void WriteGdt(IReadOnlyList<GdtSource> definitions, string path)
    {
        var parents = definitions.ToDictionary(definition => definition.Entry.Id, definition => definition.Entry.ParentId);
        var sources = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var writer = new StreamWriter(path, Encoding.Latin1, new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write });
        writer.NewLine = "\r\n";
        writer.WriteLine("{");
        foreach (var definition in definitions.OrderBy(definition => ParentCount(definition.Entry.Id, parents)))
        {
            string source = definition.Entry.SourcePath;
            if (!sources.TryGetValue(source, out var lines))
            {
                lines = File.ReadAllText(source, Encoding.Latin1).Split('\n');
                sources.Add(source, lines);
            }

            foreach (string line in lines[(definition.StartLine - 1)..definition.Entry.EndLine])
            {
                writer.WriteLine(line.TrimEnd('\r'));
            }
        }

        writer.WriteLine("}");
    }

    private static int ParentCount(long id, Dictionary<long, long?> parents)
    {
        int count = 0;
        while (parents.TryGetValue(id, out var parent) && parent.HasValue)
        {
            id = parent.Value;
            count++;
        }

        return count;
    }
}
