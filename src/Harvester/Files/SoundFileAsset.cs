namespace Harvester.Files;

internal sealed class SoundFileAsset(SourcePaths paths) : FileAsset
{
    public override string? FindPath(Asset asset)
    {
        var folders = new List<string>();
        if (paths.Language != "all")
        {
            string locale = SoundLanguage.Code(paths.Language);
            folders.Add(Path.Combine(paths.Project, "soundloc_assets", locale));
            folders.Add(Path.Combine(paths.Sdk, "soundloc_assets", locale));
        }

        folders.Add(Path.Combine(paths.Project, "sound_assets"));
        folders.Add(Path.Combine(paths.Sdk, "sound_assets"));
        folders.Add(Path.Combine(paths.Project, "soundloc_assets"));
        folders.Add(Path.Combine(paths.Sdk, "soundloc_assets"));
        return SourcePaths.FindFirst(asset.Name, [.. folders]);
    }
}
