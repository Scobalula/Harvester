using System.ComponentModel;
using Spectre.Console.Cli;

namespace Harvester.Cli;

/// <summary>
/// The settings for <see cref="BuildCommand"/>.
/// </summary>
public sealed class BuildSettings : CommandSettings
{
    /// <summary>
    /// Gets the pack folder to build.
    /// </summary>
    [CommandArgument(0, "<pack>")]
    [Description("Folder of an exported pack, or of packs exported with --separate. Files next to its folders describe it, such as package.json, README.md and LICENSE.txt.")]
    public string Pack { get; init; } = string.Empty;

    /// <summary>
    /// Gets whether to build a zip instead of a 7z.
    /// </summary>
    [CommandOption("--zip")]
    [Description("Build a zip instead of a 7z. It builds faster, but is larger.")]
    public bool IsZip { get; init; }
}
