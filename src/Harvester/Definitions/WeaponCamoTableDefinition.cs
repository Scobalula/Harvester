using Harvester.Gdt;

namespace Harvester.Definitions;

internal sealed class WeaponCamoTableDefinition(FieldTargets targets) : Definition(targets)
{
    public override DefinitionContents Read(Asset owner, GdtEntry entry)
    {
        var contents = base.Read(owner, entry);
        int count = entry.Number("numCamoTables");
        for (int i = 1; i <= count; i++)
        {
            string key = $"table_{i:00}_name";
            if (entry.Text(key) is { Length: > 0 } name)
            {
                contents.References.Add(new AssetReference(entry.Id, key, new Asset("weaponcamo", name)));
            }
        }

        return contents;
    }
}
