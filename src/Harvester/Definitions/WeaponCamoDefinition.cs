using Harvester.Gdt;

namespace Harvester.Definitions;

internal sealed class WeaponCamoDefinition(FieldTargets targets) : Definition(targets)
{
    public override bool IsOptional(Asset target)
    {
        return target.Type is "material" or "image";
    }

    public override DefinitionContents Read(Asset owner, GdtEntry entry)
    {
        var contents = base.Read(owner, entry);
        int first = entry.Number("baseIndex");
        int count = entry.Number("numCamos");
        for (int set = 1; set <= count; set++)
        {
            for (int slot = 1; slot <= 2; slot++)
            {
                string prefix = $"material{slot}_{set}_";
                string material = prefix + "material";
                string normal = prefix + "detail_normal_map";
                if (entry.Text(material) is { Length: > 0 } name)
                {
                    contents.References.Add(new AssetReference(entry.Id, material, new Asset("material", "mc/" + name)));
                }

                if (entry.Text(normal) is { Length: > 0 } image)
                {
                    contents.References.Add(new AssetReference(entry.Id, normal, new Asset("image", image)));
                }

                int bases = entry.Number(prefix + "numBaseMaterials");
                for (int i = 1; i <= bases; i++)
                {
                    string baseKey = prefix + "base_material_" + i;
                    string maskKey = $"material{slot}_{first + set - 1}_camo_mask_{i}";
                    if (entry.Text(baseKey) is { Length: > 0 } baseName)
                    {
                        contents.References.Add(new AssetReference(entry.Id, baseKey, new Asset("material", "mc/" + baseName)));
                    }

                    if (entry.Text(maskKey) is { Length: > 0 } mask)
                    {
                        contents.References.Add(new AssetReference(entry.Id, maskKey, new Asset("image", mask)));
                    }
                }
            }
        }

        return contents;
    }
}
