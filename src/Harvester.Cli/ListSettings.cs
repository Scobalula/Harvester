using System.ComponentModel;
using Spectre.Console.Cli;

namespace Harvester.Cli;

/// <summary>
/// The settings for <see cref="ListCommand"/>.
/// </summary>
public sealed class ListSettings : HarvestSettings
{
    /// <summary>
    /// Gets the assets to list.
    /// </summary>
    [CommandArgument(0, "<assets>")]
    [Description("Assets as type,name, .zpkg packages or .txt lists of assets.")]
    public string[] Assets { get; init; } = [];
}
