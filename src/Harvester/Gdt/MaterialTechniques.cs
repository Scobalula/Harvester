namespace Harvester.Gdt;

internal sealed class MaterialTechniques(string sdk, string project)
{
    private readonly Dictionary<string, MaterialTechnique> _techniques = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, string>? _paths;

    public MaterialTechnique Find(string materialType)
    {
        if (!_techniques.TryGetValue(materialType, out var technique))
        {
            _paths ??= IndexDefinitions();
            technique = new MaterialTechniqueReader(sdk, project, _paths).Read(materialType);
            _techniques.Add(materialType, technique);
        }

        return technique;
    }

    private Dictionary<string, string> IndexDefinitions()
    {
        var paths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string directory = Path.Combine(sdk, "share", "raw", "techsetdefs_stable");
        if (Directory.Exists(directory))
        {
            foreach (string path in Directory.EnumerateFiles(directory, "*" + MaterialTechniqueReader.Extension, SearchOption.AllDirectories))
            {
                paths[Path.GetFileName(path)] = path;
            }
        }

        return paths;
    }
}
