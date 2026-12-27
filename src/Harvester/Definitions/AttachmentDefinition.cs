using Harvester.Gdt;

namespace Harvester.Definitions;

internal class AttachmentDefinition(FieldTargets targets) : Definition(targets)
{
    private static readonly HashSet<string> Modes = ["_mp", "_cp", "_zm"];
    private static readonly HashSet<string> LinkedWeapons = ["altweapon", "dualwieldweapon", "splitweapon"];

    public override bool IsOptional(Asset target)
    {
        return target.Type == "fx";
    }

    protected override string GetTargetName(GdtEntry entry, GdtField field, string target)
    {
        bool inheritsMode = target == "weapon" && LinkedWeapons.Contains(field.Pattern) && HasMode(entry.Name) && !HasMode(field.Value);
        return inheritsMode ? field.Value + entry.Name[^3..] : field.Value;
    }

    private static bool HasMode(string value)
    {
        return value.Length >= 3 && Modes.Contains(value[^3..].ToLowerInvariant());
    }
}
