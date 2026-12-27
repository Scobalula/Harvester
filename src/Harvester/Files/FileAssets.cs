using Harvester.Gdt;

namespace Harvester.Files;

internal sealed class FileAssets
{
    private readonly Dictionary<string, FileAsset> _types;

    public FileAssets(SourcePaths paths, GdtDatabase database)
    {
        _types = new Dictionary<string, FileAsset>
        {
            ["animmappingtable"]     = new AnimationMappingAsset(paths),
            ["animselectortable"]    = new AnimationSelectorAsset(paths),
            ["animstatemachine"]     = new AiFileAsset(paths, "animstatemachines"),
            ["behaviorstatemachine"] = new BehaviorStateMachineAsset(paths),
            ["behaviortree"]         = new BehaviorTreeAsset(paths),
            ["fx"]                   = new FxAsset(paths, database),
            ["klf"]                  = new LensFlareAsset(paths),
            ["lightdescription"]     = new EmbeddedLightAsset(paths),
            ["localize"]             = new LocalizedStringsAsset(paths),
            ["rawfile"]              = new RawFileAsset(paths, string.Empty, string.Empty),
            ["scriptparsetree"]      = new ScriptAsset(paths),
            ["sound"]                = new SoundZoneAsset(paths),
            ["soundalias"]           = new SoundAliasAsset(paths),
            ["soundduck"]            = new RawFileAsset(paths, "sound/ducks/", ".duk"),
            ["soundfile"]            = new SoundFileAsset(paths),
            ["soundtemplate"]        = new SoundTemplateAsset(paths),
            ["streamerhint"]         = new RawFileAsset(paths, "streamerhints/", ".sth"),
            ["stringtable"]          = new SharedFileAsset(paths),
            ["ttf"]                  = new SharedFileAsset(paths),
            ["weaponfull"]           = new WeaponFullAsset(paths, database)
        };
    }

    public FileAsset? Find(string type)
    {
        return _types.GetValueOrDefault(type);
    }
}
