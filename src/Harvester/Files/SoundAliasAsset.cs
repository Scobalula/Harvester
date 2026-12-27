namespace Harvester.Files;

internal sealed class SoundAliasAsset(SourcePaths paths) : FileAsset
{
    public override string? FindPath(Asset asset)
    {
        return paths.FindSoundTable("aliases", asset.Name);
    }

    public override bool Read(SourceFile file, List<FileReference> references, Queue<SourceFile> linked)
    {
        references.AddRange(SoundTable.Read(file.Path).SelectMany(row => row.GetReferences()));
        return true;
    }
}
