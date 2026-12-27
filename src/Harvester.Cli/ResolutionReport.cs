using Harvester.Stock;
using Spectre.Console;

namespace Harvester.Cli;

internal sealed class ResolutionReport
{
    private const int MaximumColumnWidth = 60;

    private readonly string _sdk;
    private readonly StockCatalogue _catalogue;
    private readonly Resolution _resolution;
    private readonly List<SourceFile> _missingFiles;
    private readonly ILookup<Asset, string> _users;
    private readonly IAnsiConsole _errors = AnsiConsole.Create(new AnsiConsoleSettings { Out = new AnsiConsoleOutput(Console.Error) });

    private ExportResult? _exported;

    public int ExitCode => IsIncomplete ? 2 : 0;

    public bool IsEmpty => _exported is { Definitions.Count: 0, Files.Count: 0 };

    private bool IsIncomplete => _resolution.Missing.Count > 0 || _resolution.Invalid.Count > 0 || _missingFiles.Count > 0;

    private ResolutionReport(string sdk, StockCatalogue catalogue, Resolution resolution)
    {
        _sdk          = sdk;
        _catalogue    = catalogue;
        _resolution   = resolution;
        _missingFiles = resolution.Files.Where(file => !File.Exists(file.Path)).ToList();

        var definitions = resolution.Definitions.ToDictionary(source => source.Entry.Id, source => $"{source.Entry.Gdf},{source.Entry.Name}");
        var gdtUsers    = resolution.References.Select(reference => KeyValuePair.Create(reference.Target, definitions[reference.EntryId]));
        var fileUsers   = resolution.FileReferences.Select(reference => KeyValuePair.Create(reference.Target, $"{reference.Owner}"));
        _users = gdtUsers.Concat(fileUsers).Distinct().ToLookup(user => user.Key, user => user.Value);
    }

    public static ResolutionReport Create(string sdk, string project, string language, IEnumerable<string> requests)
    {
        var resolution = new AssetResolver(sdk, project, language).Resolve(requests);
        return new ResolutionReport(sdk, new StockCatalogue(sdk), resolution);
    }

    public void Export(string directory)
    {
        _exported = new PackExporter(_sdk, _catalogue).Export(_resolution, directory);
        AnsiConsole.MarkupLineInterpolated($"[green]{Path.GetFileName(Path.TrimEndingDirectorySeparator(directory))}[/]");
        Console.WriteLine($"  {_exported.Definitions.Count} definitions, {_exported.Files.Count} files exported to {directory}");
    }

    public void WriteDetails()
    {
        var references = _resolution.References.ToLookup(reference => reference.EntryId);
        foreach (var source in _resolution.Definitions)
        {
            var entry = source.Entry;
            Console.WriteLine($"{entry.Gdf},{entry.Name}  {entry.SourcePath}:{source.StartLine}-{entry.EndLine}  [{_catalogue.Classify(source)}]");
            if (source.ParentName != null)
            {
                Console.WriteLine($"  parent -> {source.ParentName}");
            }

            foreach (var reference in references[entry.Id])
            {
                string label = reference.IsSourceOnly ? " (source only)" : string.Empty;
                Console.WriteLine($"  {reference.Field} -> {reference.Target}{label}");
            }
        }

        foreach (var ignored in _resolution.Ignored)
        {
            Console.WriteLine($"Ignored {ignored}");
        }

        var fileReferences = _resolution.FileReferences.ToLookup(reference => (reference.Owner, reference.Source));
        foreach (var file in _resolution.Files.Except(_missingFiles))
        {
            string label = file.RequiresParsing ? "Pending parse" : "Source";
            Console.WriteLine($"{label} {file.Owner}  [{_catalogue.Classify(file.Path)}] {file.Path}");
            foreach (var reference in fileReferences[(file.Owner, file.Path)])
            {
                Console.WriteLine($"  {reference.Field} -> {reference.Target}");
            }
        }
    }

    public void WriteCustomContent()
    {
        var definitions = _resolution.Definitions.Select(source => Describe($"{source.Entry.Gdf},{source.Entry.Name}", _catalogue.Classify(source)));
        var files       = _resolution.Files.Except(_missingFiles).Select(file => file.Path).Distinct(StringComparer.OrdinalIgnoreCase).Select(path => Describe(GetRelativePath(path), _catalogue.Classify(path)));

        WriteSection(AnsiConsole.Console, Console.Out, "Definitions", "green", definitions.OfType<ReportLine>());
        WriteSection(AnsiConsole.Console, Console.Out, "Files", "green", files.OfType<ReportLine>());
    }

    public void WriteSummary()
    {
        Console.WriteLine();
        Console.WriteLine($"{_resolution.Definitions.Count} definitions, {_resolution.Files.Count} files, {_resolution.Ignored.Count} ignored, including stock content");
    }

    public void WriteIssues()
    {
        WriteErrors("Assets not found", _resolution.Missing.Select(asset => new ReportLine($"{asset}", DescribeUsers(_users[asset]))));
        WriteErrors("Unreadable assets", _resolution.Invalid.Select(invalid => new ReportLine($"{invalid.Key}", invalid.Value)));
        WriteErrors("Missing files", _missingFiles.GroupBy(file => file.Path, StringComparer.OrdinalIgnoreCase).Select(group => new ReportLine(GetRelativePath(group.Key), DescribeUsers(group.Select(file => $"{file.Owner}")))));

        WriteWarnings("Lines skipped", _resolution.SkippedLines.Select(line => new ReportLine(line.Text, DescribeSkipped(line))));
        WriteWarnings("Missing shaders", _resolution.MissingShaders.GroupBy(shader => shader.Name, StringComparer.OrdinalIgnoreCase).Select(group => new ReportLine(group.Key, DescribeUsers(group.Select(shader => shader.Techset)))));
        WriteWarnings("Missing assets the linker allows", _resolution.MissingOptional.Select(asset => new ReportLine($"{asset}", DescribeUsers(_users[asset]))));
        if (_exported != null)
        {
            WriteWarnings("Replaces stock files", _exported.ModifiedFiles.Select(path => new ReportLine(GetRelativePath(path), string.Empty)));
            WriteWarnings("Edited stock definitions left out", _exported.OmittedDefinitions.Select(source => new ReportLine($"{source.Entry.Gdf},{source.Entry.Name}", $"{GetRelativePath(source.Entry.SourcePath)}:{source.StartLine}")));
            WriteWarnings("Files left out, cannot tell if they are stock", _exported.OmittedFiles.Select(path => new ReportLine(GetRelativePath(path), string.Empty)));
        }

        if (IsIncomplete)
        {
            Console.Error.WriteLine();
            _errors.MarkupLine($"[red]Incomplete:[/] {_resolution.Missing.Count} not found, {_resolution.Invalid.Count} unreadable, {_missingFiles.Count} missing files");
        }
    }

    private static ReportLine? Describe(string text, StockStatus status)
    {
        if (status == StockStatus.Stock)
        {
            return null;
        }

        return new ReportLine(text, status == StockStatus.Custom ? string.Empty : $"{status}");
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

    private void WriteErrors(string title, IEnumerable<ReportLine> lines)
    {
        WriteSection(_errors, Console.Error, title, "red", lines);
    }

    private void WriteWarnings(string title, IEnumerable<ReportLine> lines)
    {
        WriteSection(_errors, Console.Error, title, "yellow", lines);
    }

    private static void WriteSection(IAnsiConsole console, TextWriter writer, string title, string color, IEnumerable<ReportLine> content)
    {
        var lines = content.ToList();
        if (lines.Count == 0)
        {
            return;
        }

        int width = Math.Min(lines.Max(line => line.Text.Length), MaximumColumnWidth);
        writer.WriteLine();
        console.MarkupLine($"[{color}]{title}[/]");
        foreach (var line in lines)
        {
            writer.WriteLine($"  {line.Text.PadRight(width)}  {line.Detail}".TrimEnd());
        }
    }
}
