using Harvester.Gdt;

namespace Harvester.Definitions;

internal sealed class AiTypeDefinition(FieldTargets targets) : Definition(targets)
{
    protected override string GetTargetName(GdtEntry entry, GdtField field, string target)
    {
        return target == "weapon" ? field.Value.Split('+')[0] : field.Value;
    }
}
