using System.Diagnostics;
using Harvester.Stock;
using Spectre.Console;

namespace Harvester.Cli;

internal sealed class ExportGuide
{
    private const string PackageChoice = "A package (.zpkg)";
    private const string AssetChoice   = "A model, weapon, effect or other asset";
    private const string LinesChoice   = "Lines from a zone file, like xmodel,john";
    private const string OpenChoice    = "Open the folder";
    private const string AgainChoice   = "Export something else";
    private const string QuitChoice    = "Quit";
    private const string SearchChoice  = "Search again";
    private const int PageSize         = 15;
    private const int PasteDelay       = 100;

    public int Run()
    {
        Console.Title = "Harvester";
        AnsiConsole.MarkupLine("[green]Harvester[/]");
        AnsiConsole.WriteLine("Exports your custom Black Ops III content as a pack you can share.");
        AnsiConsole.WriteLine("Use the arrow keys to move and Enter to choose.");
        AnsiConsole.WriteLine();

        string sdk = AskSdk();
        Console.WriteLine($"Using {sdk}");

        string choice;
        do
        {
            AnsiConsole.WriteLine();
            string? directory = null;
            try
            {
                directory = Export(sdk);
            }
            catch (Exception error)
            {
                ErrorReport.Write(error);
            }

            AnsiConsole.WriteLine();
            choice = AskNext(directory);
        }
        while (choice != QuitChoice);

        return 0;
    }

    private static string AskSdk()
    {
        string? directory = SdkDirectory.Default;
        while (!SdkDirectory.IsValid(directory))
        {
            AnsiConsole.WriteLine("Harvester needs the folder Black Ops III is installed in, with the Mod Tools.");
            directory = AskPath(new TextPrompt<string>("Paste the folder here:"));
            if (!SdkDirectory.IsValid(directory))
            {
                AnsiConsole.MarkupLine("[red]That folder does not have the Mod Tools in it.[/]");
            }
        }

        return SdkDirectory.Find(directory);
    }

    private static string AskNext(string? directory)
    {
        while (true)
        {
            var prompt = new SelectionPrompt<string>().Title("What next?");
            if (directory != null)
            {
                prompt.AddChoice(OpenChoice);
            }

            string choice = AnsiConsole.Prompt(prompt.AddChoices(AgainChoice, QuitChoice));
            if (choice != OpenChoice)
            {
                return choice;
            }

            Process.Start(new ProcessStartInfo(directory!) { UseShellExecute = true });
        }
    }

    private static string? Export(string sdk)
    {
        var catalogue = new StockCatalogue(sdk);
        var content   = new CustomContent(sdk, catalogue);
        var assets    = new List<string>();
        do
        {
            var added = AskAssets(content);
            assets.AddRange(added);
            Console.WriteLine(added.Count == 1 ? $"Added {added[0]}" : $"Added {added.Count} assets");
        }
        while (AnsiConsole.Prompt(new ConfirmationPrompt("Add something else to this pack?") { DefaultValue = false }));

        string name = assets.Select(asset => Path.GetFileNameWithoutExtension(asset.Split(',')[^1])).FirstOrDefault(part => part.Length > 0, "pack");
        assets.AddRange(AskSounds(content, name));

        string directory = AskDirectory(new PackExporter(sdk, catalogue), name);
        var requests     = new AssetRequests(sdk, sdk).Read(assets, AssetRequests.PackageClass);
        var report       = AnsiConsole.Status().Start("Finding everything it uses...", _ => ResolutionReport.Create(sdk, sdk, "all", requests));

        AnsiConsole.WriteLine();
        report.Export(directory);
        report.WriteIssues();
        if (report.IsEmpty)
        {
            AnsiConsole.MarkupLine("[yellow]Nothing was exported, because no custom content was found.[/]");
            return null;
        }

        return directory;
    }

    private static IReadOnlyList<string> AskAssets(CustomContent content)
    {
        var packages = content.FindPackages();
        string kind  = Choose("What do you want to export?", packages.Count > 0 ? [PackageChoice, AssetChoice, LinesChoice] : [AssetChoice, LinesChoice]);
        if (kind == PackageChoice)
        {
            return [Choose("Which package? You can type to search.", packages)];
        }

        return kind == LinesChoice ? AskLines() : [AskAsset(content)];
    }

    private static IReadOnlyList<string> AskLines()
    {
        AnsiConsole.WriteLine("Paste or type the lines, then press Enter on an empty line.");
        var lines = new List<string>();
        while (true)
        {
            string line = (Console.ReadLine() ?? string.Empty).Split("//")[0].Trim();
            if (line.Length > 0)
            {
                lines.Add(line);
                continue;
            }

            Thread.Sleep(PasteDelay);
            if (lines.Count > 0 && !Console.KeyAvailable)
            {
                return lines;
            }
        }
    }

    private static string AskAsset(CustomContent content)
    {
        while (true)
        {
            string text = AnsiConsole.Prompt(new TextPrompt<string>("Type part of its name:"));
            var matches = AnsiConsole.Status().Start("Searching...", _ => content.Search(text));
            if (matches.Count == 0)
            {
                AnsiConsole.MarkupLine("[yellow]No custom assets have that in their name. If you just added it, save it in APE first.[/]");
                continue;
            }

            string choice = Choose($"Found {matches.Count}. Which one? You can type to search.", [.. matches.Select(asset => $"{asset}"), SearchChoice]);
            if (choice != SearchChoice)
            {
                return choice;
            }
        }
    }

    private static IEnumerable<string> AskSounds(CustomContent content, string name)
    {
        var aliases = content.FindSoundAliases();
        if (aliases.Count == 0)
        {
            return [];
        }

        var prompt = new MultiSelectionPrompt<string>().Title("Does it have custom sounds? Press Space to tick its sound files, then Enter.").NotRequired().PageSize(PageSize).UseConverter(Markup.Escape);
        prompt.InstructionsText("[grey]Press Enter without ticking any if it has none.[/]");
        prompt.AddChoices(aliases);
        foreach (string alias in aliases.Where(alias => Path.GetFileNameWithoutExtension(alias).Equals(name, StringComparison.OrdinalIgnoreCase)))
        {
            prompt.Select(alias);
        }

        return AnsiConsole.Prompt(prompt).Select(alias => $"soundalias,{alias}");
    }

    private static string AskDirectory(PackExporter exporter, string name)
    {
        string directory = Path.Combine(AppContext.BaseDirectory, name);
        for (int i = 2; Directory.Exists(directory); i++)
        {
            directory = Path.Combine(AppContext.BaseDirectory, $"{name}_{i}");
        }

        while (true)
        {
            try
            {
                return exporter.CheckDirectory(AskPath(new TextPrompt<string>("Where should the pack go? Press Enter to use").DefaultValue(directory)));
            }
            catch (Exception error)
            {
                ErrorReport.Write(error);
            }
        }
    }

    private static string AskPath(TextPrompt<string> prompt)
    {
        return AnsiConsole.Prompt(prompt).Trim().Trim('"');
    }

    private static string Choose(string title, IReadOnlyList<string> choices)
    {
        return AnsiConsole.Prompt(new SelectionPrompt<string>().Title(title).PageSize(PageSize).EnableSearch().UseConverter(Markup.Escape).AddChoices(choices));
    }
}
