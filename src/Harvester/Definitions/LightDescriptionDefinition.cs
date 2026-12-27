using Harvester.Gdt;

namespace Harvester.Definitions;

internal sealed class LightDescriptionDefinition(FieldTargets targets) : Definition(targets)
{
    public override bool IsOptional(Asset target)
    {
        return target.Type == "light";
    }

    public override DefinitionContents Read(Asset owner, GdtEntry entry)
    {
        var contents = base.Read(owner, entry);
        string field = entry.Text("def").Length > 0 ? "def" : "lightDefName";
        string name = entry.Text(field);
        if (LightCookie.IsUsed(entry.Text("PRIMARY_TYPE"), name))
        {
            contents.References.Add(new AssetReference(entry.Id, field, new Asset("light", name)));
        }

        return contents;
    }
}
