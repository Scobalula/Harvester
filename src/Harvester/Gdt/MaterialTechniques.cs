namespace Harvester.Gdt;

internal sealed class MaterialTechniques(string sdk, string project)
{
    private const string Extension = ".techsetdef";

    private readonly Dictionary<string, MaterialTechnique> _techniques = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, string>? _paths;

    public MaterialTechnique Find(string materialType)
    {
        if (!_techniques.TryGetValue(materialType, out var technique))
        {
            _paths ??= IndexDefinitions();
            technique = new MaterialTechnique();
            technique.IsComplete = ReadDefinition(materialType + Extension, technique);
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
            foreach (string path in Directory.EnumerateFiles(directory, "*" + Extension, SearchOption.AllDirectories))
            {
                paths[Path.GetFileName(path)] = path;
            }
        }

        return paths;
    }

    private bool ReadDefinition(string name, MaterialTechnique technique)
    {
        if (!_paths!.TryGetValue(name, out string? path))
        {
            return false;
        }

        if (!technique.Files.Add(path))
        {
            return true;
        }

        bool complete = true;
        var tokens = new SourceTokens(File.ReadAllText(path), "()<>,=;");
        while (tokens.MoveNext())
        {
            if (tokens.Is("#include") && tokens.MoveNext())
            {
                string included = Path.GetFileName(tokens.Value);
                complete &= ReadDefinition(included.EndsWith(Extension, StringComparison.OrdinalIgnoreCase) ? included : included + Extension, technique);
            }
            else if (tokens.Is("source") && tokens.MoveNext() && tokens.Is("=") && tokens.MoveNext())
            {
                ReadShader(null, tokens.Value, technique);
            }
            else if (tokens.Is("map") && tokens.MoveNext() && tokens.Is("=") && tokens.MoveNext() && tokens.Is("<") && tokens.MoveNext())
            {
                technique.ImageFields.Add(tokens.Value);
            }
            else if (tokens.Is("Image") && tokens.MoveNext() && tokens.Is("(") && tokens.MoveNext())
            {
                string argument = tokens.Value;
                if (tokens.Is("<") && tokens.MoveNext())
                {
                    technique.ImageFields.Add(tokens.Value);
                }
                else if (tokens.Quoted && argument.StartsWith('<'))
                {
                    technique.ImageFields.Add(argument[1..].Split(',', '>')[0].Trim());
                }
            }
        }

        return complete;
    }

    private void ReadShader(string? directory, string name, MaterialTechnique technique)
    {
        var folders = new List<string>
        {
            Path.Combine(project, "shaders_stable"),
            Path.Combine(sdk, "share", "raw", "shaders_stable")
        };
        if (directory != null)
        {
            folders.Insert(0, directory);
        }

        string? path = folders.Select(folder => Path.GetFullPath(name, folder)).FirstOrDefault(File.Exists);
        if (path == null || !technique.Files.Add(path))
        {
            return;
        }

        var tokens = new SourceTokens(File.ReadAllText(path), "<>;");
        while (tokens.MoveNext())
        {
            if (tokens.Is("#include") && tokens.MoveNext() && (tokens.Quoted || (tokens.Is("<") && tokens.MoveNext())))
            {
                ReadShader(Path.GetDirectoryName(path), tokens.Value, technique);
            }
        }
    }
}
