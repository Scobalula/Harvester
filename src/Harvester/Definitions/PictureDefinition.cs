using Harvester.Gdt;

namespace Harvester.Definitions;

internal class PictureDefinition(FieldTargets targets, SourcePaths paths, string field) : Definition(targets)
{
    public override DefinitionContents Read(Asset owner, GdtEntry entry)
    {
        var contents = base.Read(owner, entry);
        if (entry.Text(field) is { Length: > 0 } picture)
        {
            AddPicture(owner, picture, contents);
        }

        return contents;
    }

    protected void AddPicture(Asset owner, string picture, DefinitionContents contents)
    {
        contents.Files.Add(new SourceFile(owner, paths.FindSdk(picture.Split(',')[0]), false));
    }
}
