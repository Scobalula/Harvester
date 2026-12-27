namespace Harvester.Gdt;

internal sealed class MaterialTechniqueReader(string sdk, string project, string variant, Dictionary<string, string> paths, HashSet<string> shippedShaders)
{
    public const string Extension = ".techsetdef";

    private readonly MaterialTechnique _technique = new();
    private readonly Stack<bool?> _conditions     = new();
    private string _texture                       = string.Empty;

    public MaterialTechnique Read(string materialType)
    {
        _technique.IsComplete = ReadDefinition(materialType + Extension);
        return _technique;
    }

    private bool ReadDefinition(string name)
    {
        if (!paths.TryGetValue(name, out string? path))
        {
            return false;
        }

        if (!_technique.Files.Add(path))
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
                complete &= ReadDefinition(included.EndsWith(Extension, StringComparison.OrdinalIgnoreCase) ? included : included + Extension);
            }
            else if (tokens.Is("#if"))
            {
                _conditions.Push(ReadCondition(tokens));
            }
            else if (tokens.Is("#else") && _conditions.Count > 0)
            {
                _conditions.Push(!_conditions.Pop());
            }
            else if (tokens.Is("#endif") && _conditions.Count > 0)
            {
                _conditions.Pop();
            }
            else if (tokens.Is("source") && tokens.MoveNext() && tokens.Is("=") && tokens.MoveNext())
            {
                ReadShader(null, tokens.Value);
            }
            else if (tokens.Is("Texture") && tokens.MoveNext() && tokens.Is("(") && tokens.MoveNext())
            {
                _texture = tokens.Value;
            }
            else if (tokens.Is("Image") && tokens.MoveNext() && tokens.Is("(") && tokens.MoveNext() && !tokens.Is(")"))
            {
                ReadImage(tokens);
            }
            else if (tokens.Is("map") && tokens.MoveNext() && tokens.Is("=") && tokens.MoveNext())
            {
                ReadImage(tokens);
            }
        }

        return complete;
    }

    private static bool? ReadCondition(SourceTokens tokens)
    {
        tokens.MoveNext();
        if (tokens.Is("0"))
        {
            return false;
        }

        if (tokens.Is("!TOOLSGFX"))
        {
            return true;
        }

        if (!tokens.Is("TOOLSGFX"))
        {
            return null;
        }

        tokens.MoveNext();
        return tokens.Is("!");
    }

    private void ReadImage(SourceTokens tokens)
    {
        if (_conditions.Contains(false))
        {
            return;
        }

        if (tokens.Quoted && tokens.Value.StartsWith('<'))
        {
            tokens = new SourceTokens(tokens.Value, "<>,");
            tokens.MoveNext();
        }

        string field        = string.Empty;
        string defaultImage = tokens.Value;
        if (tokens.Is("<") && tokens.MoveNext())
        {
            field        = tokens.Value;
            defaultImage = string.Empty;
            if (tokens.MoveNext() && tokens.Is(",") && tokens.MoveNext())
            {
                defaultImage = tokens.Value;
            }
        }

        _technique.Images[_texture] = new MaterialImage(field, defaultImage);
    }

    private void ReadShader(string? directory, string name)
    {
        var folders = new List<string>
        {
            Path.Combine(project, "shaders_" + variant),
            Path.Combine(sdk, "share", "raw", "shaders_" + variant)
        };
        if (directory != null)
        {
            folders.Insert(0, directory);
        }

        string path = SourcePaths.FindFirst(name, [.. folders]);
        if (!File.Exists(path))
        {
            if (IsRequired(name))
            {
                _technique.MissingShaders.Add(name);
            }

            return;
        }

        if (!_technique.Files.Add(path))
        {
            return;
        }

        var tokens = new SourceTokens(File.ReadAllText(path), "<>;");
        while (tokens.MoveNext())
        {
            if (tokens.Is("#include") && tokens.MoveNext() && (tokens.Quoted || (tokens.Is("<") && tokens.MoveNext())))
            {
                ReadShader(Path.GetDirectoryName(path), tokens.Value);
            }
        }
    }

    private bool IsRequired(string shader)
    {
        string name = shader.Replace('\\', '/');
        return !_conditions.Contains(false) && !shippedShaders.Contains(name) && !name.StartsWith("ToolsGfx/", StringComparison.OrdinalIgnoreCase);
    }
}
