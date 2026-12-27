namespace Harvester.Gdt;

internal sealed class MaterialTechniques(string sdk, string project, string variant)
{
    public const string Linker = "stable";
    public const string Tools  = "stable_toolsgfx";

    private readonly Dictionary<string, MaterialTechnique> _techniques = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, string>? _paths;
    private HashSet<string>? _shippedShaders;

    public MaterialTechnique Find(string materialType)
    {
        if (!_techniques.TryGetValue(materialType, out var technique))
        {
            _paths          ??= IndexDefinitions();
            _shippedShaders ??= ReadShippedShaders();
            technique = new MaterialTechniqueReader(sdk, project, variant, _paths, _shippedShaders).Read(materialType);
            _techniques.Add(materialType, technique);
        }

        return technique;
    }

    private Dictionary<string, string> IndexDefinitions()
    {
        var paths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string directory = Path.Combine(sdk, "share", "raw", "techsetdefs_" + variant);
        if (Directory.Exists(directory))
        {
            foreach (string path in Directory.EnumerateFiles(directory, "*" + MaterialTechniqueReader.Extension, SearchOption.AllDirectories))
            {
                paths[Path.GetFileName(path)] = path;
            }
        }

        return paths;
    }

    private HashSet<string> ReadShippedShaders()
    {
        string path = Path.Combine(sdk, "pc", "raw", "shaderHashes.csv");
        return File.ReadLines(path).Select(line => line.Split(',')[0]).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
}
