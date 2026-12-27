using Spectre.Console.Cli;

namespace Harvester.Cli;

/// <summary>
/// Lists the custom content assets use.
/// </summary>
public sealed class ListCommand : HarvestCommand<ListSettings>
{
    /// <inheritdoc/>
    public override int Execute(CommandContext context, ListSettings settings, CancellationToken cancellationToken)
    {
        var report = Resolve(settings, settings.Assets);
        if (settings.Verbose)
        {
            report.WriteDetails();
        }
        else
        {
            report.WriteCustomContent();
        }

        report.WriteSummary();
        report.WriteIssues();
        return report.ExitCode;
    }
}
