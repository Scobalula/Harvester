using Spectre.Console.Cli;

namespace Harvester.Cli;

/// <summary>
/// Exports custom assets and their dependencies as a pack.
/// </summary>
public sealed class ExportCommand : HarvestCommand<ExportSettings>
{
    /// <inheritdoc/>
    public override int Execute(CommandContext context, ExportSettings settings, CancellationToken cancellationToken)
    {
        string[] assets  = settings.Arguments[..^1];
        string directory = Path.GetFullPath(settings.Arguments[^1]);
        var report       = Resolve(settings, assets);
        if (settings.Verbose)
        {
            report.WriteDetails();
        }

        if (settings.IsSeparate)
        {
            report.ExportSeparately(AssetRequests.Separate(assets).ToDictionary(pack => pack.Key, pack => Resolve(settings, pack.Value).Resolution, StringComparer.OrdinalIgnoreCase), directory);
        }
        else
        {
            report.Export(directory);
        }

        report.WriteIssues();
        return report.ExitCode;
    }
}
