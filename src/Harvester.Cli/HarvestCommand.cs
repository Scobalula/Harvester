using Spectre.Console.Cli;

namespace Harvester.Cli;

/// <summary>
/// Resolves the requested assets for a command.
/// </summary>
/// <typeparam name="TSettings">The settings of the command.</typeparam>
public abstract class HarvestCommand<TSettings> : Command<TSettings> where TSettings : HarvestSettings
{
    private protected static ResolutionReport Resolve(HarvestSettings settings, IEnumerable<string> assets)
    {
        string sdk     = SdkDirectory.Find(settings.Sdk);
        string project = Path.GetFullPath(settings.Project ?? sdk);
        if (!Directory.Exists(project))
        {
            throw new DirectoryNotFoundException($"The project '{project}' does not exist.");
        }

        var requests = new AssetRequests(sdk, project).Read(assets, settings.Class);
        var report   = ResolutionReport.Create(sdk, project, settings.Language, requests);
        if (settings.Verbose)
        {
            report.WriteDetails();
        }

        return report;
    }
}
