using Harvester.Gdt;

namespace Harvester.Files;

internal sealed class FxAsset(SourcePaths paths, GdtDatabase database) : RawFileAsset(paths, "fx/", ".efx")
{
    public override bool Read(SourceFile file, List<FileReference> references, Queue<SourceFile> linked)
    {
        new FxReferences(file.Path, SourceText.Read(file.Path), references, database).Read();
        return true;
    }
}
