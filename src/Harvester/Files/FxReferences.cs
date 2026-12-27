using Harvester.Gdt;

namespace Harvester.Files;

internal sealed class FxReferences(string path, string text, List<FileReference> references, GdtDatabase database)
{
    private static readonly HashSet<string> VisualFields = new(StringComparer.Ordinal)
    {
        "billboardSprite", "orientedSprite", "rotatedSprite", "cloud", "tail", "line", "trail", "decal", "model",
        "dynamicLight", "dynamicLight2", "light", "spotLight", "runner", "dynamicSound", "lensFlare", "beamSource", "beamTarget"
    };

    private static readonly Dictionary<string, string[]> MaterialPrefixes = new(StringComparer.Ordinal)
    {
        ["billboardSprite"] = ["ei/"],
        ["cloud"]           = ["ec/"],
        ["decal"]           = ["", "vd/", "vdd/"],
        ["line"]            = ["ei/"],
        ["orientedSprite"]  = ["ei/"],
        ["rotatedSprite"]   = ["ei/"],
        ["tail"]            = ["ei/"],
        ["trail"]           = ["el/"]
    };

    private static readonly Dictionary<string, string> LightTypes = new(StringComparer.Ordinal)
    {
        ["dynamicLight"]  = "lightdescription",
        ["dynamicLight2"] = "light",
        ["spotLight"]     = "light"
    };

    private readonly SourceTokens _tokens = new(text, "{};");

    public void Read()
    {
        if (!_tokens.MoveNext() || !_tokens.Is("iwfx"))
        {
            throw new InvalidDataException($"Missing FX header in '{path}'.");
        }

        if (!_tokens.MoveNext() || !int.TryParse(_tokens.Value, out int version) || version is < 1 or > 3)
        {
            throw new InvalidDataException($"Unsupported FX version in '{path}'.");
        }

        bool inSegments = false;
        while (_tokens.MoveNext())
        {
            if (_tokens.Is("{"))
            {
                inSegments = true;
                ReadSegment();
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
    }

    private void ReadSegment()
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
            if (isVisual)
            {
                if (visualType != null)
                {
                    throw new InvalidDataException($"Multiple visual types in '{path}' at line {_tokens.Line}.");
                }

                visualType = field;
                if (field == "dynamicLight2")
                {
                    foreach (var light in FxLightBlocks.Read(_tokens, path))
                    {
                        if (light.Cookie is { } cookie)
                        {
                            visuals.Add(cookie);
                        }
                    }

                    continue;
                }

                ReadField(values);
                visuals.AddRange(values);
            }
            else
            {
                ReadField(isFlags || isEffect ? values : null);
                if (isFlags)
                {
                    flags.UnionWith(values);
                }
                else if (isEffect && values.Count > 0)
                {
                    effects[field] = values[0];
                }
            }
        }

        if (!_tokens.Is("}"))
        {
            throw new InvalidDataException($"Unterminated FX segment in '{path}'.");
        }

        if (visualType == null || flags.Contains("dontExport"))
        {
            return;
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

        if (visualType == "lensFlare" && visuals.Count > 0)
        {
            string id = Guid.TryParseExact(visuals[0], "D", out var guid) ? guid.ToString("D") : Guid.Empty.ToString("D");
            Add(visualType, "klf", id, true);
            return;
        }

        if (visualType == "beamSource")
        {
            ReadBeams(visuals);
            return;
        }

        foreach (string visual in visuals)
        {
            AddVisual(visualType, visual, flags);
        }
    }

    private void AddVisual(string visualType, string visual, HashSet<string> flags)
    {
        if (MaterialPrefixes.TryGetValue(visualType, out string[]? prefixes))
        {
            foreach (string prefix in prefixes)
            {
                AddMaterial(visualType, prefix, visual);
            }
        }
        else if (LightTypes.TryGetValue(visualType, out string? lightType))
        {
            Add(visualType, lightType, visual, visualType == "dynamicLight2");
        }
        else if (visualType == "runner")
        {
            Add(visualType, "fx", RemoveExtension(visual), true);
        }
        else if (visualType == "model")
        {
            Add(visualType, "xmodel", visual, false);
            if (flags.Contains("modelUsesPhysics") && NeedsDefaultPhysics(visual))
            {
                Add("modelUsesPhysics", "physpreset", "default", false);
            }
        }
    }

    private void ReadBeams(List<string> names)
    {
        foreach (string name in names)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            var target = new Asset("beam", name);
            var beam = database.FindEntry(target.Type, target.Name);
            references.Add(new FileReference(path, "beamSource", target, beam == null));
            if (beam != null && beam.Number("useVirtualTarget") == 0)
            {
                break;
            }
        }
    }

    private bool NeedsDefaultPhysics(string model)
    {
        if (string.IsNullOrWhiteSpace(model))
        {
            return false;
        }

        var target = new Asset("xmodel", model);
        return database.FindEntry(target.Type, target.Name) is { } entry && entry.Text("physicsPreset").Length == 0;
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
