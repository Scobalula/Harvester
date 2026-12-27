using Spectre.Console.Cli;

namespace Harvester.Cli;

/// <summary>
/// Builds an exported pack into one file.
/// </summary>
public sealed class BuildCommand : Command<BuildSettings>
{
    /// <inheritdoc/>
    public override int Execute(CommandContext context, BuildSettings settings, CancellationToken cancellationToken)
    {
        BuildReport.Build(new PackageBuilder(settings.Pack), cancellationToken);
        return 0;
    }
}
