namespace Harvester.Files;

internal abstract class FileAsset
{
    public virtual bool IsFallback => false;

    public abstract string? FindPath(Asset asset);

    public virtual bool Read(SourceFile file, List<FileReference> references, Queue<SourceFile> linked)
    {
        return true;
    }
}
