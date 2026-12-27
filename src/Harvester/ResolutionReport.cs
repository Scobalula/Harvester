using Harvester.Gdt;
using Harvester.Stock;

namespace Harvester;

/// <summary>
/// Describes the custom content and issues of a resolution.
/// </summary>
public sealed class ResolutionReport
{
    private readonly string _sdk;
    private readonly ILookup<Asset, string> _users;

    /// <summary>
    /// Gets the resolution the report is about.
    /// </summary>
    public Resolution Resolution { get; }

    /// <summary>
    /// Gets the files that do not exist.
    /// </summary>
    public IReadOnlyList<SourceFile> MissingFiles { get; }

    /// <summary>
    /// Gets the custom definitions in shipped GDTs, which cannot be exported.
    /// </summary>
    public IReadOnlyList<GdtSource> MisplacedDefinitions { get; }

    /// <summary>
    /// Gets the definitions that are not stock.
    /// </summary>
    public IReadOnlyList<ReportLine> Definitions { get; }

    /// <summary>
    /// Gets the existing files that are not stock.
    /// </summary>
    public IReadOnlyList<ReportLine> Files { get; }

    /// <summary>
    /// Gets what is missing or could not be read, with errors first.
    /// </summary>
    public IReadOnlyList<ReportSection> Issues { get; }

    /// <summary>
    /// Gets whether something the assets need is missing or could not be read.
    /// </summary>
    public bool IsIncomplete => Issues.Any(section => section.IsError);

    /// <summary>
    /// Describes a resolution.
    /// </summary>
    /// <param name="sdk">The SDK installation directory.</param>
    /// <param name="catalogue">The catalogue of shipped content.</param>
    /// <param name="resolution">The resolved assets and files.</param>
    public ResolutionReport(string sdk, StockCatalogue catalogue, Resolution resolution)
    {
        _sdk       = sdk;
        Resolution = resolution;

        var names       = resolution.Definitions.ToDictionary(source => source.Entry.Id, source => $"{source.Entry.Gdf},{source.Entry.Name}");
        var gdtUsers    = resolution.References.Select(reference => KeyValuePair.Create(reference.Target, names[reference.EntryId]));
        var fileUsers   = resolution.FileReferences.Select(reference => KeyValuePair.Create(reference.Target, $"{reference.Owner}"));
        var definitions = resolution.Definitions.Select(source => Describe(source.Entry.Gdf, source.Entry.Name, catalogue.Classify(source)));

        _users               = gdtUsers.Concat(fileUsers).Distinct().ToLookup(user => user.Key, user => user.Value);
        MissingFiles         = resolution.Files.Where(file => !File.Exists(file.Path)).ToList();
        MisplacedDefinitions = resolution.Definitions.GroupBy(source => source.Entry.SourcePath, StringComparer.OrdinalIgnoreCase).Where(group => catalogue.Classify(group.Key) != StockStatus.Custom).SelectMany(group => group).Where(source => catalogue.Classify(source) == StockStatus.Custom).ToList();
        Definitions          = definitions.OfType<ReportLine>().ToList();
        Files                = resolution.Files.Except(MissingFiles).Select(file => file.Path).Distinct(StringComparer.OrdinalIgnoreCase).Select(path => Describe(string.Empty, GetRelativePath(path), catalogue.Classify(path))).OfType<ReportLine>().ToList();
        Issues               = FindIssues();
    }

    /// <summary>
    /// Describes what an export replaces, changes or leaves out.
    /// </summary>
    /// <param name="packs">The exported packs.</param>
    /// <returns>The sections that have lines.</returns>
    public IReadOnlyList<ReportSection> GetExportIssues(IReadOnlyList<ExportResult> packs)
    {
        return RemoveEmpty(
        [
            new ReportSection("Replaces stock files", false, DescribePaths(packs.SelectMany(pack => pack.ModifiedFiles))),
            new ReportSection("Edited stock definitions left out", false, DescribeSources(packs.SelectMany(pack => pack.OmittedDefinitions))),
            new ReportSection("Files left out, cannot tell if they are stock", false, DescribePaths(packs.SelectMany(pack => pack.OmittedFiles)))
        ]);
    }

    private List<ReportLine> DescribePaths(IEnumerable<string> paths)
    {
        return paths.Select(path => new ReportLine(string.Empty, GetRelativePath(path), string.Empty)).ToList();
    }

    private List<ReportLine> DescribeSources(IEnumerable<GdtSource> sources)
    {
        return sources.Select(source => new ReportLine(source.Entry.Gdf, source.Entry.Name, $"{GetRelativePath(source.Entry.SourcePath)}:{source.StartLine}")).ToList();
    }

    private IReadOnlyList<ReportSection> FindIssues()
    {
        return RemoveEmpty(
        [
            new ReportSection("Assets not found", true, Resolution.Missing.Select(asset => new ReportLine(asset.Type, asset.Name, DescribeUsers(_users[asset]))).ToList()),
            new ReportSection("Unreadable assets", true, Resolution.Invalid.Select(invalid => new ReportLine(invalid.Key.Type, invalid.Key.Name, invalid.Value)).ToList()),
            new ReportSection("Missing files", true, MissingFiles.GroupBy(file => file.Path, StringComparer.OrdinalIgnoreCase).Select(group => new ReportLine(string.Empty, GetRelativePath(group.Key), DescribeUsers(group.Select(file => $"{file.Owner}")))).ToList()),
            new ReportSection("Left out, move these from the stock GDT to your own", true, DescribeSources(MisplacedDefinitions)),
            new ReportSection("Lines skipped", false, Resolution.SkippedLines.Select(line => new ReportLine(string.Empty, line.Text, DescribeSkipped(line))).ToList()),
            new ReportSection("Missing shaders", false, Resolution.MissingShaders.GroupBy(shader => shader.Name, StringComparer.OrdinalIgnoreCase).Select(group => new ReportLine(string.Empty, group.Key, DescribeUsers(group.Select(shader => shader.Techset)))).ToList()),
            new ReportSection("Missing assets the linker allows", false, Resolution.MissingOptional.Select(asset => new ReportLine(asset.Type, asset.Name, DescribeUsers(_users[asset]))).ToList())
        ]);
    }

    private static IReadOnlyList<ReportSection> RemoveEmpty(IEnumerable<ReportSection> sections)
    {
        return sections.Where(section => section.Lines.Count > 0).ToList();
    }

    private static ReportLine? Describe(string type, string name, StockStatus status)
    {
        if (status == StockStatus.Stock)
        {
            return null;
        }

        return new ReportLine(type, name, status == StockStatus.Custom ? string.Empty : $"{status}");
    }

    private string DescribeSkipped(SkippedLine line)
    {
        return line.Source == null ? line.Reason : $"{line.Reason}  {GetRelativePath(line.Source)}";
    }

    private static string DescribeUsers(IEnumerable<string> users)
    {
        var names = users.Distinct().ToList();
        if (names.Count == 0)
        {
            return string.Empty;
        }

        return names.Count == 1 ? $"used by {names[0]}" : $"used by {names[0]} and {names.Count - 1} more";
    }

    private string GetRelativePath(string path)
    {
        string relative = Path.GetRelativePath(_sdk, path);
        return relative.StartsWith("..", StringComparison.Ordinal) ? path : relative;
    }
}
