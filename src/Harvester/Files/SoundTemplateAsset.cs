namespace Harvester.Files;

internal sealed class SoundTemplateAsset : FileAsset
{
    private readonly Lazy<Dictionary<string, string>> _files;

    public SoundTemplateAsset(SourcePaths paths)
    {
        _files = new Lazy<Dictionary<string, string>>(() => FindTemplates(paths));
    }

    public override string? FindPath(Asset asset)
    {
        return _files.Value.GetValueOrDefault(asset.Name);
    }

    public override bool Read(SourceFile file, List<FileReference> references, Queue<SourceFile> linked)
    {
        var rows = SoundTable.Read(file.Path).Where(row => row.Name.Equals(file.Owner.Name, StringComparison.OrdinalIgnoreCase));
        references.AddRange(rows.SelectMany(row => row.GetReferences()));
        return true;
    }

    private static Dictionary<string, string> FindTemplates(SourcePaths paths)
    {
        var files   = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var folders = new[] { paths.Project, Path.Combine(paths.Sdk, "share", "raw") }.Select(root => Path.Combine(root, "sound", "templates"));
        foreach (string path in folders.Where(Directory.Exists).SelectMany(folder => Directory.EnumerateFiles(folder, "*.csv", SearchOption.AllDirectories)))
        {
            foreach (var row in SoundTable.Read(path))
            {
                files.TryAdd(row.Name, path);
            }
        }

        return files;
    }
}
