using Harvester.Gdt;

namespace Harvester.Definitions;

internal sealed class CustomizationColorDefinition(FieldTargets targets) : PrefixedMaterialDefinition(targets, "mc/")
{
    private static readonly string[] Channels = ["red", "green", "blue", "alpha"];

    protected override bool IsUsed(GdtEntry entry, GdtField field, string target)
    {
        if (!field.IsIndexed)
        {
            return true;
        }

        string[] parts = field.Key.Split('_');
        int part = int.Parse(parts[0].AsSpan(1));
        if (part > entry.Number("numParts"))
        {
            return false;
        }

        string prefix = parts[0] + "_";
        int bases = entry.Number(prefix + "numBaseMaterials");
        if (parts[1].Length != 2 || parts[1][0] != 'c')
        {
            return int.Parse(parts[^1]) <= bases;
        }

        int channel = int.Parse(parts[1].AsSpan(1));
        bool hasMask = Enumerable.Range(1, bases).Any(i => entry.Text(prefix + "camo_mask_" + i).Length > 0);
        return hasMask ? entry.Number(prefix + "mask_" + Channels[channel]) != 0 : channel == 0;
    }
}
