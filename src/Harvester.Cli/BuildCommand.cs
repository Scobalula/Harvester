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
        var format = settings.IsZip ? PackageFormat.Zip : PackageFormat.SevenZip;
        foreach (var builder in PackageBuilder.Find(settings.Pack))
        {
            BuildReport.Build(builder, format, cancellationToken);
        }

        return 0;
    }
}
