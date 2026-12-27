using Harvester.Gdt;

namespace Harvester.Definitions;

internal sealed class CountedDefinition(FieldTargets targets, string? countField) : Definition(targets)
{
    protected override bool IsUsed(GdtEntry entry, GdtField field, string target)
    {
        return field.IsWithinCount(entry, countField ?? field.Pattern.TrimEnd('#') + "Count");
    }
}
