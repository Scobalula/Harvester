using Harvester.Gdt;

namespace Harvester.Definitions;

internal sealed class StagedDefinition(FieldTargets targets, string materialPrefix) : PrefixedMaterialDefinition(targets, materialPrefix)
{
    protected override bool IsUsed(GdtEntry entry, GdtField field, string target)
    {
        return !field.IsIndexed || int.Parse(field.Key.AsSpan(1, 2)) < entry.Number("num_stages");
    }
}
