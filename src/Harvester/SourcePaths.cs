namespace Harvester;

internal sealed class SourcePaths(string sdk, string project, string language)
{
    public string Sdk      => sdk;
    public string Project  => project;
    public string Language => language;

    public string FindSdk(string relative)
    {
        return Path.GetFullPath(relative, sdk);
    }

    public string FindModelExport(string relative)
    {
        return Path.GetFullPath(relative, Path.Combine(sdk, "model_export"));
    }

    public string FindAnimationExport(string relative)
    {
        return Path.GetFullPath(relative, Path.Combine(sdk, "xanim_export"));
    }

    public string FindRaw(string relative)
    {
        return FindFirst(relative, project, Path.Combine(sdk, "share", "raw"));
    }

    public string FindShared(string relative)
    {
        return FindFirst(relative, project, Path.Combine(sdk, "share"), Path.Combine(sdk, "share", "raw"));
    }

    public string FindSoundTable(string folder, string relative)
    {
        string path = Path.Combine("sound", folder, relative.Replace('\\', '/'));
        return FindFirst(path, Path.Combine(project, language), project, Path.Combine(sdk, "share", "raw"));
    }

    public static string FindFirst(string relative, params string[] folders)
    {
        var paths = folders.Select(folder => Path.GetFullPath(relative, folder)).ToArray();
        return paths.FirstOrDefault(File.Exists) ?? paths[^1];
    }
}
