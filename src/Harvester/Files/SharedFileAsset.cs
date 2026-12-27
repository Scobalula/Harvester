namespace Harvester.Files;

internal sealed class SharedFileAsset(SourcePaths paths) : FileAsset
{
    public override string? FindPath(Asset asset)
    {
        return paths.FindShared(asset.Name);
    }
}
