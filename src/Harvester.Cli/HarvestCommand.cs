using Harvester.Stock;
using Spectre.Console.Cli;

namespace Harvester.Cli;

/// <summary>
/// Resolves the requested assets for a command.
/// </summary>
/// <typeparam name="TSettings">The settings of the command.</typeparam>
public abstract class HarvestCommand<TSettings> : Command<TSettings> where TSettings : HarvestSettings
{
    private const string SdkVariable = "TA_TOOLS_PATH";

    private protected static ResolutionReport Resolve(HarvestSettings settings, IEnumerable<string> assets)
    {
        string sdk     = FindSdk(settings.Sdk);
        string project = Path.GetFullPath(settings.Project ?? sdk);
        if (!Directory.Exists(project))
        {
            throw new DirectoryNotFoundException($"The project '{project}' does not exist.");
        }

        var requests   = new AssetRequests(sdk, project).Read(assets, settings.Class);
        var resolution = new AssetResolver(sdk, project, settings.Language).Resolve(requests);
        var report     = new ResolutionReport(sdk, new StockCatalogue(sdk), resolution);
        if (settings.Verbose)
        {
            report.WriteDetails();
        }

        return report;
    }

    private static string FindSdk(string? directory)
    {
        directory ??= Environment.GetEnvironmentVariable(SdkVariable);
        if (string.IsNullOrWhiteSpace(directory))
        {
            throw new DirectoryNotFoundException($"Cannot find the SDK. Use --sdk or set {SdkVariable}.");
        }

        string sdk = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        if (!File.Exists(Path.Combine(sdk, "gdtdb", "gdt.db")))
        {
            throw new FileNotFoundException($@"'{sdk}' is not a Black Ops III SDK. It has no gdtdb\gdt.db.");
        }

        return sdk;
    }
}
