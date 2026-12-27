namespace Harvester;

/// <summary>
/// Finds the Black Ops III installation that has the Mod Tools.
/// </summary>
public static class SdkDirectory
{
    private const string Variable = "TA_TOOLS_PATH";

    /// <summary>
    /// Gets the directory the Mod Tools set, or null if they have not been opened.
    /// </summary>
    public static string? Default => Environment.GetEnvironmentVariable(Variable);

    /// <summary>
    /// Checks and cleans up a directory.
    /// </summary>
    /// <param name="directory">The directory, or null to use the default.</param>
    /// <returns>The full path of the SDK.</returns>
    public static string Find(string? directory)
    {
        directory ??= Default;
        if (string.IsNullOrWhiteSpace(directory))
        {
            throw new DirectoryNotFoundException($"Cannot find the SDK. Use --sdk or set {Variable}.");
        }

        if (!IsValid(directory))
        {
            throw new FileNotFoundException($@"'{directory}' is not a Black Ops III SDK. It has no gdtdb\gdt.db.");
        }

        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
    }

    /// <summary>
    /// Checks if a directory has the Mod Tools in it.
    /// </summary>
    /// <param name="directory">The directory to check.</param>
    /// <returns>Whether it has a GDT database.</returns>
    public static bool IsValid(string? directory)
    {
        return !string.IsNullOrWhiteSpace(directory) && File.Exists(Path.Combine(directory, "gdtdb", "gdt.db"));
    }
}
