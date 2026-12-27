using Harvester.Gdt;

namespace Harvester.Definitions;

internal sealed class PlayerStyleDefinition(FieldTargets targets) : Definition(targets)
{
    protected override bool IsUsed(GdtEntry entry, GdtField field, string target)
    {
        if (field.Pattern != "color_#_#")
        {
            return true;
        }

        string[] parts = field.Key.Split('_');
        int accent = int.Parse(parts[1]);
        return accent <= entry.Number("accentColorCount") && int.Parse(parts[2]) <= entry.Number($"accentColor{accent}OptionsCount");
    }
}
