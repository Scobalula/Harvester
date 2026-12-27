using Harvester.Gdt;

namespace Harvester.Definitions;

internal class PrefixedMaterialDefinition(FieldTargets targets, string prefix) : Definition(targets)
{
    protected override string GetTargetName(GdtEntry entry, GdtField field, string target)
    {
        return target == "material" ? prefix + field.Value : field.Value;
    }
}
