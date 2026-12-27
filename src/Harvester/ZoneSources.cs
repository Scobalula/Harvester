namespace Harvester;

internal sealed class ZoneSources(string sdk, string project)
{
    private const int MaximumDepth = 32;

    private readonly HashSet<string> _defines   = ["PC", "ZONENAME", "XFILE_VERSION"];
    private readonly Queue<SourceFile> _queued  = new();
    private readonly List<SourceFile> _packages = [];
    private readonly List<SkippedLine> _skipped = [];

    public IReadOnlyList<SourceFile> Packages => _packages;
    public IReadOnlyList<SkippedLine> Skipped => _skipped;

    public void Queue(Asset owner, string include)
    {
        _queued.Enqueue(new SourceFile(owner, FindPackage(null, Path.ChangeExtension(include, ".zpkg")), false));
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

    public void Skip(string line, string? source, string reason)
    {
        _skipped.Add(new SkippedLine(line, source, reason));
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
                string name     = directive.FirstOrDefault() ?? string.Empty;
                string argument = directive.Length > 1 ? directive[1] : string.Empty;
                if (name == "if")
                {
                    if (!conditions.Contains(false))
                    {
                        Skip(line, source, "#if is not supported, so its assets were kept");
                    }

                    conditions.Push(true);
                    continue;
                }

                if (ReadCondition(name, argument, conditions) || conditions.Contains(false))
                {
                    continue;
                }

                if (name != "include")
                {
                    ReadDefine(name, argument, line, source);
                    continue;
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
            if (parts.Length < 2 || type.Length == 0 || !Asset.HasName(type, parts[1]))
            {
                Skip(line, source, "Expected type,name");
                continue;
            }

            if (type is not ("include" or ">class"))
            {
                yield return line;
                continue;
            }

            string path = type == "include" ? FindPackage(source, parts[1] + ".zpkg") : FindRequired(source, parts[1] + ".class");
            if (type == "include")
            {
                _packages.Add(new SourceFile(new Asset(type, parts[1]), path, false));
                if (!File.Exists(path))
                {
                    continue;
                }
            }

            foreach (string included in ReadFile(path, depth + 1))
            {
                yield return included;
            }
        }
    }

    private void ReadDefine(string directive, string argument, string line, string? source)
    {
        string name = argument.Split((char[]?)null, 2)[0];
        if (directive == "define")
        {
            _defines.Add(name);
        }
        else if (directive == "undef")
        {
            _defines.Remove(name);
        }
        else
        {
            Skip(line, source, "Unknown directive");
        }
    }

    private bool ReadCondition(string directive, string argument, Stack<bool> conditions)
    {
        if (directive is "ifdef" or "ifndef")
        {
            conditions.Push(_defines.Contains(argument) == (directive == "ifdef"));
            return true;
        }

        if (conditions.Count == 0 || directive is not ("else" or "endif"))
        {
            return false;
        }

        bool condition = conditions.Pop();
        if (directive == "else")
        {
            conditions.Push(!condition);
        }

        return true;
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

    private string FindPackage(string? source, string name)
    {
        return Find(source, name) ?? Path.GetFullPath(Path.Combine(sdk, "share", "zone_source", name));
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
