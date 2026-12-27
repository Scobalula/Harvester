namespace Harvester.Files;

internal sealed class EmbeddedLightAsset(SourcePaths paths) : FileAsset
{
    private readonly FxLightIndex _lights = new(paths.Sdk, paths.Project);

    public override bool IsFallback => true;

    public override string? FindPath(Asset asset)
    {
        return _lights.Find(asset.Name)?.Path;
    }

    public override bool Read(SourceFile file, List<FileReference> references, Queue<SourceFile> linked)
    {
        if (_lights.Find(file.Owner.Name)?.Cookie is { } cookie)
        {
            references.Add(new FileReference(file.Path, "dynamicLight2", new Asset("light", cookie), true));
        }

        return true;
    }
}
