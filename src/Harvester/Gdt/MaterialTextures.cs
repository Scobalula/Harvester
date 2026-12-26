namespace Harvester.Gdt;

internal sealed class MaterialTextures(string sdk)
{
    private readonly Dictionary<string, HashSet<string>> _fields = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, string>? _paths;

    public bool Uses(string materialType, string field)
    {
        if (!_fields.TryGetValue(materialType, out var fields))
        {
            _paths ??= IndexDefinitions();
            fields = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!ReadFields(materialType, fields, visited))
            {
                fields.Clear();
            }

            _fields.Add(materialType, fields);
        }

        return fields.Count == 0 || fields.Contains(field);
    }

    private Dictionary<string, string> IndexDefinitions()
    {
        var paths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string directory = Path.Combine(sdk, "share", "raw", "techsetdefs_stable");
        if (Directory.Exists(directory))
        {
            foreach (string path in Directory.EnumerateFiles(directory, "*.techsetdef", SearchOption.AllDirectories))
            {
                paths[Path.GetFileNameWithoutExtension(path)] = path;
            }
        }

        return paths;
    }

    private bool ReadFields(string name, HashSet<string> fields, HashSet<string> visited)
    {
        if (!visited.Add(name))
        {
            return true;
        }

        if (!_paths!.TryGetValue(name, out string? path))
        {
            return false;
        }

        var tokens = new SourceTokens(File.ReadAllText(path), "()<>,=;");
        while (tokens.MoveNext())
        {
            if (tokens.Is("#include") && tokens.MoveNext())
            {
                if (!ReadFields(Path.GetFileNameWithoutExtension(tokens.Value), fields, visited))
                {
                    return false;
                }
            }
            else if (tokens.Is("Image") && tokens.MoveNext() && tokens.Is("(") && tokens.MoveNext())
            {
                string argument = tokens.Value;
                if (tokens.Is("<") && tokens.MoveNext())
                {
                    fields.Add(tokens.Value);
                }
                else if (tokens.Quoted && argument.StartsWith('<'))
                {
                    fields.Add(argument[1..].Split(',', '>')[0].Trim());
                }
            }
        }

        return true;
    }
}
