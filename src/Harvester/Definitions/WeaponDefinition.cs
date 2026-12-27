using Harvester.Gdt;

namespace Harvester.Definitions;

internal sealed class WeaponDefinition(FieldTargets targets, SourcePaths paths) : AttachmentDefinition(targets)
{
    private const int CosmeticVariantCount = 44;

    private static readonly HashSet<string> AccuracyTypes = ["bullet", "projectile", "gas"];
    private static readonly HashSet<string> LinkedWeapons = ["altweapon", "dualwieldweapon", "splitweapon"];
    private static readonly string[] SharedTables         = ["gamedata/playeranim/playeranimtypes.txt", "gamedata/weapons/common/attachmenttable.csv", "weapon_gripanims.csv"];

    private bool _hasSharedTables;

    public override DefinitionContents Read(Asset owner, GdtEntry entry)
    {
        var contents = base.Read(owner, entry);
        if (!_hasSharedTables)
        {
            _hasSharedTables = true;
            contents.Files.AddRange(SharedTables.Select(table => new SourceFile(owner, paths.FindRaw(table), false)));
        }

        if (AccuracyTypes.Contains(entry.Text("weaponType")))
        {
            AddGraph(owner, "aivsai", entry.Text("aiVsAiAccuracyGraph"), contents);
            AddGraph(owner, "aivsplayer", entry.Text("aiVsPlayerAccuracyGraph"), contents);
        }

        int variants = entry.Fields.Count(field => field.Key.StartsWith("acv_", StringComparison.OrdinalIgnoreCase) && field.Value is string { Length: > 0 });
        if (variants < CosmeticVariantCount)
        {
            contents.References.Add(new AssetReference(entry.Id, "acv", new Asset("attachmentcosmeticvariant", "defaultattachmentcosmeticvariant")));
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
