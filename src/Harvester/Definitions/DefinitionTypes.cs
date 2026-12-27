using Harvester.Gdt;

namespace Harvester.Definitions;

internal sealed class DefinitionTypes
{
    private static readonly string[] CountedTypes = ["accoladelist", "charactercustomizationtable", "collectiblelist", "gallery_imagelist", "maptable", "medalcase", "medaltable", "objectivelist", "playerbodytype", "trainingsimratinglist"];
    private static readonly string[] EffectTypes  = ["beam", "flametable", "laser", "tracer"];

    private readonly Dictionary<string, Definition> _types;
    private readonly Definition _default;

    public DefinitionTypes(SourcePaths paths, GdtDatabase database, IReadOnlySet<string> bundleTypes)
    {
        var targets     = new FieldTargets(database, bundleTypes);
        var attachment  = new AttachmentDefinition(targets);
        var playerStyle = new PlayerStyleDefinition(targets);

        _default = new Definition(targets);
        _types   = new Dictionary<string, Definition>
        {
            ["aitype"]             = new AiTypeDefinition(targets),
            ["attachment"]         = attachment,
            ["attachmentunique"]   = attachment,
            ["bonuszmdata"]        = new RawFileDefinition(targets, paths, "gamedata/tables/cpzm", "weaponsTable"),
            ["customizationcolor"] = new CustomizationColorDefinition(targets),
            ["duprenderbundle"]    = new StagedDefinition(targets, "mc/"),
            ["emblem"]             = new PictureDefinition(targets, paths, "emblemMap"),
            ["image"]              = new ImageDefinition(targets, paths),
            ["light"]              = new PictureDefinition(targets, paths, "cookieImage"),
            ["lightdescription"]   = new LightDescriptionDefinition(targets),
            ["material"]           = new MaterialDefinition(targets, paths),
            ["playerbodystyle"]    = playerStyle,
            ["playerhelmetstyle"]  = playerStyle,
            ["postfxbundle"]       = new StagedDefinition(targets, string.Empty),
            ["rumble"]             = new RawFileDefinition(targets, paths, "rumble", "highRumbleFile", "lowRumbleFile"),
            ["sanim"]              = new SiegeAnimationDefinition(targets, paths, database),
            ["tagfx"]              = new CountedDefinition(targets, "tagFXItemCount"),
            ["vehicle"]            = new VehicleDefinition(targets, paths),
            ["vehiclesounddef"]    = new RawFileDefinition(targets, paths, "vehicle", "engineGraph"),
            ["weaponcamo"]         = new WeaponCamoDefinition(targets),
            ["weaponcamotable"]    = new WeaponCamoTableDefinition(targets),
            ["xanim"]              = new AnimationDefinition(targets, paths),
            ["xcam"]               = new CameraDefinition(targets, paths),
            ["xmodel"]             = new ModelDefinition(targets, paths, database)
        };

        Register(CountedTypes, new CountedDefinition(targets, null));
        Register(EffectTypes, new PrefixedMaterialDefinition(targets, "el/"));
        Register(GdtDatabase.WeaponTypes, new WeaponDefinition(targets, paths));
    }

    public Definition Find(string gdf)
    {
        return _types.GetValueOrDefault(gdf, _default);
    }

    private void Register(IEnumerable<string> gdfs, Definition definition)
    {
        foreach (string gdf in gdfs)
        {
            _types.Add(gdf, definition);
        }
    }
}
