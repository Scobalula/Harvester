using Harvester.Gdt;

namespace Harvester.Definitions;

internal sealed class VehicleDefinition(FieldTargets targets, SourcePaths paths) : RawFileDefinition(targets, paths, "vehicle", "accelGraph", "steerGraph")
{
    protected override bool IsUsed(GdtEntry entry, GdtField field, string target)
    {
        return field.Pattern != "lightfxname#" || field.IsWithinCount(entry, "lightFx_numslots");
    }
}
