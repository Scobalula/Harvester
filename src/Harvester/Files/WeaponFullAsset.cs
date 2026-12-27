using Harvester.Gdt;

namespace Harvester.Files;

internal sealed class WeaponFullAsset(SourcePaths paths, GdtDatabase database) : FileAsset
{
    public override string? FindPath(Asset asset)
    {
        return paths.FindRaw("gamedata/weapons/common/attachmentmappingstable.csv");
    }

    public override bool Read(SourceFile file, List<FileReference> references, Queue<SourceFile> linked)
    {
        linked.Enqueue(new SourceFile(file.Owner, paths.FindRaw("gamedata/weapons/common/attachmenttable.csv"), false));
        new WeaponAttachments(file.Path, file.Owner.Name, references, database).Read();
        return true;
    }
}
