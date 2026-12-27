using System.ComponentModel;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Harvester.Cli;

/// <summary>
/// The settings for <see cref="ExportCommand"/>.
/// </summary>
public sealed class ExportSettings : HarvestSettings
{
    /// <summary>
    /// Gets the assets followed by the directory to export to.
    /// </summary>
    [CommandArgument(0, "<assets>")]
    [Description("Assets as type,name, .zpkg packages or .txt lists of assets, followed by a new directory to export to.")]
    public string[] Arguments { get; init; } = [];

    /// <summary>
    /// Gets whether to export each asset to its own pack.
    /// </summary>
    [CommandOption("--separate")]
    [Description("Export each asset to its own pack, with what they share in another pack.")]
    public bool IsSeparate { get; init; }

    /// <inheritdoc/>
    public override ValidationResult Validate()
    {
        bool hasDirectory = Arguments.Length > 1 && !Arguments[^1].Contains(',') && !Arguments[^1].EndsWith(".zpkg", StringComparison.OrdinalIgnoreCase) && !AssetRequests.IsList(Arguments[^1]);
        return hasDirectory ? ValidationResult.Success() : ValidationResult.Error("Give at least one asset, then the directory to export to.");
    }
}
