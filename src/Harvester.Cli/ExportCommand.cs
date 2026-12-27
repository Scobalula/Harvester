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
        var report = Resolve(settings, settings.Arguments[..^1]);
        report.Export(Path.GetFullPath(settings.Arguments[^1]));
        report.WriteIssues();
        return report.ExitCode;
    }
}
