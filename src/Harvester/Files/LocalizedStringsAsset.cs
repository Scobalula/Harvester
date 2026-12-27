namespace Harvester.Files;

internal sealed class LocalizedStringsAsset(SourcePaths paths) : FileAsset
{
    public override string? FindPath(Asset asset)
    {
        string file = asset.Name;
        if (file.StartsWith('@'))
        {
            int separator = file.IndexOf('/');
            file = separator < 0 ? "_" : file[1..separator];
        }

        string raw = Path.Combine(paths.Sdk, "share", "raw");
        string[] folders =
        [
            Path.Combine(paths.Project, paths.Language),
            Path.Combine(paths.Project, "english"),
            paths.Project,
            Path.Combine(raw, paths.Language),
            Path.Combine(raw, "english"),
            raw
        ];
        return SourcePaths.FindFirst(Path.Combine("localizedstrings", file + ".str"), folders);
    }
}
