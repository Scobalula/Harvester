using System.Diagnostics;
using Harvester.Stock;
using Spectre.Console;

namespace Harvester.Cli;

internal sealed class ExportGuide
{
    private const string ExportChoice  = "Export content from the Mod Tools";
    private const string PackChoice    = "Build an exported pack into one file";
    private const string PackageChoice = "A package (.zpkg)";
    private const string AssetChoice   = "A model, weapon, effect or other asset";
    private const string LinesChoice   = "Lines from a zone file, like xmodel,john";
    private const string OpenChoice    = "Open the folder";
    private const string BuildChoice   = "Build it into one file to share";
    private const string AgainChoice   = "Do something else";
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
            string? pack   = null;
            string? folder = null;
            try
            {
                if (Choose("What do you want to do?", [ExportChoice, PackChoice]) == ExportChoice)
                {
                    pack   = Export(sdk);
                    folder = pack;
                }
                else
                {
                    folder = Build(AskPath(new TextPrompt<string>("Paste the folder of the pack:")));
                }
            }
            catch (Exception error)
            {
                ErrorReport.Write(error);
            }

            AnsiConsole.WriteLine();
            choice = AskNext(pack, folder);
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

    private static string AskNext(string? pack, string? folder)
    {
        while (true)
        {
            var prompt = new SelectionPrompt<string>().Title("What next?");
            if (folder != null)
            {
                prompt.AddChoice(OpenChoice);
            }

            if (pack != null)
            {
                prompt.AddChoice(BuildChoice);
            }

            string choice = AnsiConsole.Prompt(prompt.AddChoices(AgainChoice, QuitChoice));
            if (choice == OpenChoice)
            {
                Process.Start(new ProcessStartInfo(folder!) { UseShellExecute = true });
            }
            else if (choice == BuildChoice)
            {
                try
                {
                    folder = Build(pack!);
                    pack   = null;
                }
                catch (Exception error)
                {
                    ErrorReport.Write(error);
                }
            }
            else
            {
                return choice;
            }
        }
    }

    private static string? Build(string pack)
    {
        var builder = new PackageBuilder(pack);
        if (File.Exists(builder.InfoPath))
        {
            Console.WriteLine($"Using the details in {builder.InfoPath}");
        }
        else
        {
            Console.WriteLine($"To include a readme or license, put README.md or LICENSE.txt in {builder.PackDirectory} now.");
            AskInfo(Path.GetFileName(builder.PackDirectory)).Write(builder.InfoPath);
        }

        BuildReport.Build(builder);
        return Path.GetDirectoryName(builder.OutputPath);
    }

    private static PackageInfo AskInfo(string name)
    {
        return new PackageInfo
        {
            Name        = AnsiConsole.Prompt(new TextPrompt<string>("Name:").DefaultValue(name)).Trim(),
            Version     = AnsiConsole.Prompt(new TextPrompt<string>("Version:").DefaultValue("1.0")).Trim(),
            Author      = AskOptional("Author"),
            Description = AskOptional("Description"),
            Website     = AskOptional("Website")
        };
    }

    private static string? AskOptional(string title)
    {
        string text = AnsiConsole.Prompt(new TextPrompt<string>($"{title} (press Enter to skip):").AllowEmpty()).Trim();
        return text.Length > 0 ? text : null;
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
