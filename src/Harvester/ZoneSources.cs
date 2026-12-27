namespace Harvester;

internal sealed class ZoneSources(string sdk, string project)
{
    private const int MaximumDepth = 32;

    private static readonly HashSet<string> Defines = ["PC", "ZONENAME", "XFILE_VERSION"];
    private readonly Queue<SourceFile> _queued      = new();
    private readonly List<SourceFile> _packages     = [];

    public IReadOnlyList<SourceFile> Packages => _packages;

    public void Queue(Asset owner, string include)
    {
        string name = Path.ChangeExtension(include, ".zpkg");
        string path = Find(null, name) ?? Path.Combine(sdk, "share", "zone_source", name);
        _queued.Enqueue(new SourceFile(owner, Path.GetFullPath(path), false));
    }

    public IEnumerable<string> ReadQueued()
    {
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (_queued.TryDequeue(out var package))
        {
            _packages.Add(package);
            if (!visited.Add(package.Path) || !File.Exists(package.Path))
            {
                continue;
            }

            foreach (string line in ReadFile(package.Path, 0))
            {
                yield return line;
            }
        }
    }

    public IEnumerable<string> Expand(IEnumerable<string> lines)
    {
        return Expand(lines, null, 0);
    }

    private IEnumerable<string> ReadFile(string path, int depth)
    {
        if (depth > MaximumDepth)
        {
            throw new InvalidDataException($"Zone includes are nested too deeply at '{path}'.");
        }

        return Expand(RemoveBlockComments(File.ReadAllText(path)).Split('\n'), path, depth);
    }

    private IEnumerable<string> Expand(IEnumerable<string> lines, string? source, int depth)
    {
        var conditions = new Stack<bool>();
        foreach (string text in lines)
        {
            string line = text.Split("//")[0].Trim();
            if (line.Length == 0)
            {
                continue;
            }

            if (line[0] == '#')
            {
                string[] directive = line[1..].Split((char[]?)null, 2, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                string argument = directive.Length > 1 ? directive[1] : string.Empty;
                if (ReadCondition(directive.FirstOrDefault(), argument, conditions) || conditions.Contains(false))
                {
                    continue;
                }

                if (directive.FirstOrDefault() != "include")
                {
                    throw new InvalidDataException($"Unsupported zone directive '{line}' in '{source}'.");
                }

                foreach (string included in ReadFile(FindRequired(source, argument.Trim('"', '<', '>')), depth + 1))
                {
                    yield return included;
                }

                continue;
            }

            if (conditions.Contains(false))
            {
                continue;
            }

            string[] parts = line.Split(',', StringSplitOptions.TrimEntries);
            string type = parts[0].ToLowerInvariant();
            if (type is not ("include" or ">class") || parts.Length < 2 || parts[1].Length == 0)
            {
                yield return line;
                continue;
            }

            string path = FindRequired(source, parts[1] + (type == "include" ? ".zpkg" : ".class"));
            if (type == "include")
            {
                _packages.Add(new SourceFile(new Asset(type, parts[1]), path, false));
            }

            foreach (string included in ReadFile(path, depth + 1))
            {
                yield return included;
            }
        }
    }

    private static bool ReadCondition(string? directive, string argument, Stack<bool> conditions)
    {
        switch (directive)
        {
            case "ifdef":
                conditions.Push(Defines.Contains(argument));
                return true;
            case "ifndef":
                conditions.Push(!Defines.Contains(argument));
                return true;
            case "else" when conditions.Count > 0:
                conditions.Push(!conditions.Pop());
                return true;
            case "endif" when conditions.Count > 0:
                conditions.Pop();
                return true;
            case "if":
                throw new InvalidDataException($"Unsupported zone condition '#if {argument}'.");
            default:
                return false;
        }
    }

    private static string RemoveBlockComments(string text)
    {
        int start = text.IndexOf("/*", StringComparison.Ordinal);
        while (start >= 0)
        {
            int end = text.IndexOf("*/", start + 2, StringComparison.Ordinal);
            text = text[..start] + (end < 0 ? string.Empty : text[(end + 2)..]);
            start = text.IndexOf("/*", start, StringComparison.Ordinal);
        }

        return text;
    }

    private string FindRequired(string? source, string name)
    {
        return Find(source, name) ?? throw new FileNotFoundException($"Cannot find the zone source '{name}'.");
    }

    private string? Find(string? source, string name)
    {
        var folders = new List<string>
        {
            Path.Combine(project, "zone_source"),
            Path.Combine(sdk, "share", "zone_source")
        };
        if (source != null)
        {
            folders.Insert(0, Path.GetDirectoryName(source)!);
        }

        return folders.Select(folder => Path.GetFullPath(name, folder)).FirstOrDefault(File.Exists);
    }
}
