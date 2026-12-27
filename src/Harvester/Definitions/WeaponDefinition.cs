using Harvester.Gdt;

namespace Harvester.Definitions;

internal sealed class WeaponDefinition(FieldTargets targets, SourcePaths paths) : AttachmentDefinition(targets)
{
    private static readonly HashSet<string> AccuracyTypes = ["bullet", "projectile", "gas"];
    private static readonly HashSet<string> LinkedWeapons = ["altweapon", "dualwieldweapon", "splitweapon"];

    public override DefinitionContents Read(Asset owner, GdtEntry entry)
    {
        var contents = base.Read(owner, entry);
        if (AccuracyTypes.Contains(entry.Text("weaponType")))
        {
            AddGraph(owner, "aivsai", entry.Text("aiVsAiAccuracyGraph"), contents);
            AddGraph(owner, "aivsplayer", entry.Text("aiVsPlayerAccuracyGraph"), contents);
        }

        var emptyVariant = entry.Fields.FirstOrDefault(field => field.Key.StartsWith("acv_", StringComparison.OrdinalIgnoreCase) && field.Value is "");
        if (emptyVariant.Key != null)
        {
            contents.References.Add(new AssetReference(entry.Id, emptyVariant.Key, new Asset("attachmentcosmeticvariant", "defaultattachmentcosmeticvariant")));
        }

        if (entry.Number("bShowModelInEachHand") != 0 && entry.Number("customBool4") != 0 && entry.Text("worldModel") is { Length: > 0 } model)
        {
            contents.References.Add(new AssetReference(entry.Id, "worldModel", new Asset("xmodel", model + "_left")));
        }

        return contents;
    }

    protected override string GetTable(GdtEntry entry)
    {
        return "weapon";
    }

    protected override string GetTargetName(GdtEntry entry, GdtField field, string target)
    {
        return LinkedWeapons.Contains(field.Pattern) ? WeaponName.WithMode(field.Value, WeaponName.GetMode(entry.Name)) : field.Value;
    }

    private void AddGraph(Asset owner, string folder, string graph, DefinitionContents contents)
    {
        if (graph.Length > 0)
        {
            contents.Files.Add(new SourceFile(owner, paths.FindRaw(Path.Combine("accuracy", folder, graph)), false));
        }
    }
}
