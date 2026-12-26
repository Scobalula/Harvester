using Harvester.Gdt;

namespace Harvester;

internal sealed class FxReferences(string path, string text, List<FileReference> references)
{
    private static readonly HashSet<string> VisualFields = new(StringComparer.Ordinal)
    {
        "billboardSprite", "orientedSprite", "rotatedSprite", "cloud", "tail", "line", "trail", "decal", "model",
        "dynamicLight", "dynamicLight2", "light", "spotLight", "runner", "dynamicSound", "lensFlare", "beamSource", "beamTarget"
    };

    private readonly SourceTokens _tokens = new(text, "{};");

    public bool Read()
    {
        if (!_tokens.MoveNext() || !_tokens.Is("iwfx") || !_tokens.MoveNext() || !int.TryParse(_tokens.Value, out int version) || version is < 1 or > 3)
        {
            throw new InvalidDataException($"Unsupported FX header in '{path}'.");
        }

        bool complete = true;
        bool inSegments = false;
        while (_tokens.MoveNext())
        {
            if (_tokens.Is("{"))
            {
                inSegments = true;
                complete &= ReadSegment();
            }
            else if (!inSegments)
            {
                ReadField(null);
            }
            else
            {
                throw new InvalidDataException($"Expected an FX segment in '{path}' at line {_tokens.Line}.");
            }
        }

        return complete;
    }

    private bool ReadSegment()
    {
        var flags = new HashSet<string>(StringComparer.Ordinal);
        var effects = new Dictionary<string, string>(StringComparer.Ordinal);
        var values = new List<string>();
        var visuals = new List<string>();
        string? visualType = null;
        while (_tokens.MoveNext() && !_tokens.Is("}"))
        {
            string field = _tokens.Value;
            values.Clear();
            bool isVisual = VisualFields.Contains(field);
            bool isFlags = field is "editorFlags" or "flags" or "extraFlags";
            bool isEffect = field is "fxOnImpact" or "fxOnDeath" or "emission" or "attachment";
            ReadField(isVisual || isFlags || isEffect ? values : null);
            if (isVisual)
            {
                if (visualType != null)
                {
                    throw new InvalidDataException($"Multiple visual types in '{path}' at line {_tokens.Line}.");
                }

                visualType = field;
                visuals.AddRange(values);
            }
            else if (isFlags)
            {
                flags.UnionWith(values);
            }
            else if (isEffect && values.Count > 0)
            {
                effects[field] = values[0];
            }
        }

        if (!_tokens.Is("}"))
        {
            throw new InvalidDataException($"Unterminated FX segment in '{path}'.");
        }

        if (visualType == null || flags.Contains("dontExport"))
        {
            return true;
        }

        AddEffect(effects, "emission");
        if (flags.Contains("playOnTouch"))
        {
            AddEffect(effects, "fxOnImpact");
        }

        if (flags.Contains("playOnDeath"))
        {
            AddEffect(effects, "fxOnDeath");
        }

        if (flags.Contains("playAttached"))
        {
            AddEffect(effects, "attachment");
        }

        foreach (string visual in visuals)
        {
            switch (visualType)
            {
                case "billboardSprite":
                case "orientedSprite":
                case "rotatedSprite":
                case "tail":
                case "line":
                    AddMaterial(visualType, "ei/", visual);
                    break;
                case "trail":
                    AddMaterial(visualType, "el/", visual);
                    break;
                case "cloud":
                    AddMaterial(visualType, "ec/", visual);
                    break;
                case "decal":
                    AddMaterial(visualType, "", visual);
                    AddMaterial(visualType, "vd/", visual);
                    AddMaterial(visualType, "vdd/", visual);
                    break;
                case "model":
                    Add(visualType, "xmodel", visual, false);
                    break;
                case "runner":
                    Add(visualType, "fx", RemoveExtension(visual), true);
                    break;
            }
        }

        if (visuals.Count == 0)
        {
            return true;
        }

        return visualType switch
        {
            "dynamicLight" or "dynamicLight2" or "lensFlare" or "spotLight" => false,
            "model" => !flags.Contains("modelUsesPhysics"),
            _ => true
        };
    }

    private void ReadField(List<string>? values)
    {
        int depth = 0;
        while (_tokens.MoveNext())
        {
            if (_tokens.Is("{"))
            {
                depth++;
            }
            else if (_tokens.Is("}"))
            {
                if (--depth < 0)
                {
                    break;
                }
            }
            else if (depth == 0 && _tokens.Is(";"))
            {
                return;
            }
            else if (depth <= 1)
            {
                values?.Add(_tokens.Value);
            }
        }

        throw new InvalidDataException($"Expected ';' in '{path}' at line {_tokens.Line}.");
    }

    private void AddMaterial(string field, string prefix, string name)
    {
        if (!string.IsNullOrWhiteSpace(name))
        {
            Add(field, "material", prefix + (name == "$default" ? "gfx_debug_missing_fx" : name), false);
        }
    }

    private void AddEffect(Dictionary<string, string> effects, string field)
    {
        if (effects.TryGetValue(field, out string? name))
        {
            Add(field, "fx", RemoveExtension(name), true);
        }
    }

    private void Add(string field, string type, string name, bool optional)
    {
        if (!string.IsNullOrWhiteSpace(name))
        {
            references.Add(new FileReference(path, field, new Asset(type, name), optional));
        }
    }

    private static string RemoveExtension(string name)
    {
        return name[..^Path.GetExtension(name).Length];
    }
}
