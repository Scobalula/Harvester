namespace Harvester.Files;

internal sealed class LensFlareAsset(SourcePaths paths) : FileAsset
{
    private readonly LensFlareLibrary _library = new(paths.Sdk);

    public override string? FindPath(Asset asset)
    {
        return _library.Find(asset.Name)?.Path;
    }

    public override bool Read(SourceFile file, List<FileReference> references, Queue<SourceFile> linked)
    {
        var flare = _library.Find(file.Owner.Name)!;
        AddImage(file, "grimeName", flare.Grime, references);
        foreach (string texture in flare.Textures)
        {
            AddImage(file, "textureName", texture, references);
        }

        return true;
    }

    private static void AddImage(SourceFile file, string field, string image, List<FileReference> references)
    {
        if (!string.IsNullOrWhiteSpace(image) && !image.Equals("$white", StringComparison.OrdinalIgnoreCase))
        {
            references.Add(new FileReference(file.Path, field, new Asset("image", image), false));
        }
    }
}
