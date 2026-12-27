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
        foreach (var builder in PackageBuilder.Find(settings.Pack))
        {
            BuildReport.Build(builder, cancellationToken);
        }

        return 0;
    }
}
