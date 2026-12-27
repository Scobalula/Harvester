namespace Harvester.Files;

internal class RawFileAsset(SourcePaths paths, string prefix, string suffix) : FileAsset
{
    public override string? FindPath(Asset asset)
    {
        return paths.FindRaw(prefix + asset.Name + suffix);
    }
}
