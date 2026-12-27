using System.ComponentModel;
using Spectre.Console.Cli;

namespace Harvester.Cli;

/// <summary>
/// The options shared by every command.
/// </summary>
public abstract class HarvestSettings : CommandSettings
{
    /// <summary>
    /// Gets the SDK directory.
    /// </summary>
    [CommandOption("--sdk <DIRECTORY>")]
    [Description("Black Ops III directory. Defaults to TA_TOOLS_PATH, which the Mod Tools set.")]
    public string? Sdk { get; init; }

    /// <summary>
    /// Gets the mod or usermap directory.
    /// </summary>
    [CommandOption("--project <DIRECTORY>")]
    [Description("Mod or usermap directory to search before the SDK.")]
    public string? Project { get; init; }

    /// <summary>
    /// Gets the language of localized asset lists and strings.
    /// </summary>
    [CommandOption("--language <NAME>")]
    [Description("Language for localized asset lists and strings.")]
    [DefaultValue("all")]
    public string Language { get; init; } = "all";

    /// <summary>
    /// Gets the zone class that supplies the ignore lists.
    /// </summary>
    [CommandOption("--class <NAME>")]
    [Description("Zone class that supplies the ignore lists. Packages and lists use zm_mod_level.")]
    public string? Class { get; init; }

    /// <summary>
    /// Gets whether to print every definition, reference and file.
    /// </summary>
    [CommandOption("-v|--verbose")]
    [Description("Print every definition, reference and file, including stock ones.")]
    public bool Verbose { get; init; }
}
