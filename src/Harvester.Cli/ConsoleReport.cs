using Harvester.Stock;
using Spectre.Console;

namespace Harvester.Cli;

internal sealed class ConsoleReport
{
    private const int MaximumColumnWidth = 60;

    private readonly string _sdk;
    private readonly StockCatalogue _catalogue;
    private readonly ResolutionReport _report;
    private readonly IAnsiConsole _errors = AnsiConsole.Create(new AnsiConsoleSettings { Out = new AnsiConsoleOutput(Console.Error) });

    private IReadOnlyList<ExportResult> _exported = [];

    public Resolution Resolution => _report.Resolution;

    public int ExitCode => _report.IsIncomplete ? 2 : 0;

    public ConsoleReport(string sdk, string project, string language, IEnumerable<string> requests)
    {
        _sdk       = sdk;
        _catalogue = new StockCatalogue(sdk);
        _report    = new ResolutionReport(sdk, _catalogue, new AssetResolver(sdk, project, language).Resolve(requests));
    }

    public void Export(string directory)
    {
        _exported = [new PackExporter(_sdk, _catalogue).Export(Resolution, directory, new Progress<int>(), CancellationToken.None)];
        WriteExported();
    }

    public void ExportSeparately(IReadOnlyDictionary<string, Resolution> packs, string directory)
    {
        _exported = new PackExporter(_sdk, _catalogue).ExportSeparately(packs, directory, new Progress<int>(), CancellationToken.None);
        WriteExported();
    }

    public void WriteDetails()
    {
        var resolution = _report.Resolution;
        var references = resolution.References.ToLookup(reference => reference.EntryId);
        foreach (var source in resolution.Definitions)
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

        foreach (var ignored in resolution.Ignored)
        {
            Console.WriteLine($"Ignored {ignored}");
        }

        var fileReferences = resolution.FileReferences.ToLookup(reference => (reference.Owner, reference.Source));
        foreach (var file in resolution.Files.Except(_report.MissingFiles))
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
        WriteSection(AnsiConsole.Console, Console.Out, "Definitions", "green", _report.Definitions);
        WriteSection(AnsiConsole.Console, Console.Out, "Files", "green", _report.Files);
    }

    public void WriteSummary()
    {
        var resolution = _report.Resolution;
        Console.WriteLine();
        Console.WriteLine($"{resolution.Definitions.Count} definitions, {resolution.Files.Count} files, {resolution.Ignored.Count} ignored, including stock content");
    }

    public void WriteIssues()
    {
        WriteIssues(_report.Issues);
        WriteIssues(_report.GetExportIssues(_exported));

        if (_report.IsIncomplete)
        {
            Console.Error.WriteLine();
            _errors.MarkupLine($"[red]Incomplete:[/] {_report.Resolution.Missing.Count} not found, {_report.Resolution.Invalid.Count} unreadable, {_report.MissingFiles.Count} missing files, {_report.MisplacedDefinitions.Count} in stock GDTs");
        }
    }

    private void WriteExported()
    {
        foreach (var pack in _exported)
        {
            AnsiConsole.MarkupLineInterpolated($"[green]{Path.GetFileName(pack.Directory)}[/]");
            Console.WriteLine($"  {pack.Definitions.Count} definitions, {pack.Files.Count} files exported to {pack.Directory}");
        }
    }

    private void WriteIssues(IEnumerable<ReportSection> sections)
    {
        foreach (var section in sections)
        {
            WriteSection(_errors, Console.Error, section.Title, section.IsError ? "red" : "yellow", section.Lines);
        }
    }

    private static void WriteSection(IAnsiConsole console, TextWriter writer, string title, string color, IReadOnlyList<ReportLine> lines)
    {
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
