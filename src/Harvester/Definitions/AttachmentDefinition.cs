using Harvester.Gdt;

namespace Harvester.Definitions;

internal class AttachmentDefinition(FieldTargets targets) : Definition(targets)
{
    public override bool IsOptional(Asset target)
    {
        return target.Type == "fx";
    }
}
