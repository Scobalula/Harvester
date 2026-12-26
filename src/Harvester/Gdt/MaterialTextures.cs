using System.Text.RegularExpressions;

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

        foreach (string line in File.ReadLines(path))
        {
            string text = line.TrimStart();
            if (text.StartsWith("#include", StringComparison.Ordinal))
            {
                string include = text[8..].Trim().Trim('"');
                if (!ReadFields(Path.GetFileNameWithoutExtension(include), fields, visited))
                {
                    return false;
                }
            }
            else if (!text.StartsWith("//", StringComparison.Ordinal))
            {
                var image = Regex.Match(text, """\bImage\s*\(\s*"?<\s*(\w+)""");
                if (image.Success)
                {
                    fields.Add(image.Groups[1].Value);
                }
            }
        }

        return true;
    }
}
