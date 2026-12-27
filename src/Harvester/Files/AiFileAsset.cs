namespace Harvester.Files;

internal class AiFileAsset(SourcePaths paths, string folder) : FileAsset
{
    public override string? FindPath(Asset asset)
    {
        return FindAiFile($"{folder}/{asset.Name}");
    }

    protected string FindAiFile(string relative)
    {
        string path = paths.FindRaw(relative);
        if (File.Exists(path))
        {
            return path;
        }

        string fallback = paths.FindSdk(relative);
        return File.Exists(fallback) ? fallback : path;
    }
}
