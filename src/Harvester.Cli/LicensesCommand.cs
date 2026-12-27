using Spectre.Console.Cli;

namespace Harvester.Cli;

/// <summary>
/// Prints the licenses of Harvester and the libraries in it.
/// </summary>
public sealed class LicensesCommand : Command
{
    /// <inheritdoc/>
    public override int Execute(CommandContext context, CancellationToken cancellationToken)
    {
        using var output = Console.OpenStandardOutput();
        foreach (string name in new[] { "LICENSE", "THIRD-PARTY-NOTICES.txt" })
        {
            using var stream = typeof(LicensesCommand).Assembly.GetManifestResourceStream(name)!;
            stream.CopyTo(output);
        }

        return 0;
    }
}
