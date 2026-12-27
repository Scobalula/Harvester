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
    /// Writes the custom definitions to one GDT and copies custom and modified files. Missing files are skipped.
    /// </summary>
    /// <param name="resolution">The resolved assets and files.</param>
    /// <param name="directory">A new or empty directory outside the SDK. Its name becomes the GDT name.</param>
    /// <param name="progress">Receives the percentage that is done.</param>
    /// <param name="cancellationToken">Stops the export and leaves what was written.</param>
    /// <returns>The exported and omitted content.</returns>
    public ExportResult Export(Resolution resolution, string directory, IProgress<int> progress, CancellationToken cancellationToken)
    {
        string target          = CheckDirectory(directory);
        var definitions        = new List<GdtSource>();
        var omittedDefinitions = new List<GdtSource>();
        foreach (var definition in resolution.Definitions)
        {
            var status = _catalogue.Classify(definition);
            if (status == StockStatus.Custom)
            {
                definitions.Add(definition);
            }
            else if (status != StockStatus.Stock)
            {
                omittedDefinitions.Add(definition);
            }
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

        for (int i = 0; i < files.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string destination = Path.Combine(target, Path.GetRelativePath(_sdk, files[i]));
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(files[i], destination);
            progress.Report((i + 1) * 100 / files.Count);
        }

        if (definitions.Count > 0)
        {
            string gdt = Path.Combine(target, "source_data", Path.GetFileName(target) + ".gdt");
            WriteGdt(definitions, gdt);
            File.SetLastWriteTimeUtc(gdt, definitions.Max(definition => File.GetLastWriteTimeUtc(definition.Entry.SourcePath)));
        }

        return new ExportResult(definitions, files, modifiedFiles, omittedDefinitions, omittedFiles);
    }

    private bool IsInsideSdk(string path)
    {
        string relative = Path.GetRelativePath(_sdk, path);
        return !Path.IsPathRooted(relative) && relative != ".." && !relative.StartsWith(@"..\", StringComparison.Ordinal);
    }

    private static void WriteGdt(List<GdtSource> definitions, string path)
    {
        var parents = definitions.ToDictionary(definition => definition.Entry.Id, definition => definition.Entry.ParentId);
        var sources = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var writer = new StreamWriter(path, false, Encoding.Latin1);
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
