namespace Harvester.Cli;

internal static class SdkDirectory
{
    private const string Variable = "TA_TOOLS_PATH";

    public static string? Default => Environment.GetEnvironmentVariable(Variable);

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

    public static bool IsValid(string? directory)
    {
        return !string.IsNullOrWhiteSpace(directory) && File.Exists(Path.Combine(directory, "gdtdb", "gdt.db"));
    }
}
