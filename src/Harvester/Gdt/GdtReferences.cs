using System.Text.Json;
using System.Text.RegularExpressions;

namespace Harvester.Gdt;

internal sealed class GdtReferences(string sdk)
{
    private static readonly Dictionary<string, Dictionary<string, string>> Targets = LoadTargets();
    private readonly MaterialTextures _textures = new(sdk);

    public IEnumerable<AssetReference> Read(GdtEntry entry)
    {
        string type = GdtDatabase.WeaponTypes.Contains(entry.Gdf) ? "weapon" : entry.Gdf;
        if (Targets.TryGetValue(type, out var fields))
        {
            foreach (var (key, value) in entry.Fields)
            {
                if (value is not string text || string.IsNullOrWhiteSpace(text))
                {
                    continue;
                }

                string pattern = Regex.Replace(key, "[0-9]+", "#");
                if (!fields.TryGetValue(pattern, out string? target))
                {
                    continue;
                }

                if (type == "material" && target == "image" && !_textures.Uses(entry.Text("materialType"), key))
                {
                    continue;
                }

                if (target == "material" && type is "beam" or "flametable" or "laser" or "tracer")
                {
                    text = "el/" + text;
                }

                yield return new AssetReference(entry.Id, key, new Asset(target, text));
            }
        }

        if (type == "xmodel")
        {
            foreach (var reference in ModelMaterials(entry))
            {
                yield return reference;
            }
        }

        if (type == "weaponcamo")
        {
            foreach (var reference in CamoMaterials(entry))
            {
                yield return reference;
            }
        }

        if (type == "weaponcamotable")
        {
            int count = Convert.ToInt32(entry.Fields["numCamoTables"]);
            for (int i = 1; i <= count; i++)
            {
                string key = $"table_{i:00}_name";
                if (entry.Text(key) is { Length: > 0 } name)
                {
                    yield return new AssetReference(entry.Id, key, new Asset("weaponcamo", name));
                }
            }
        }
    }

    private static IEnumerable<AssetReference> CamoMaterials(GdtEntry entry)
    {
        int first = Convert.ToInt32(entry.Fields["baseIndex"]);
        int count = Convert.ToInt32(entry.Fields["numCamos"]);
        for (int set = 1; set <= count; set++)
        {
            for (int slot = 1; slot <= 2; slot++)
            {
                string prefix = $"material{slot}_{set}_";
                string material = prefix + "material";
                string normal = prefix + "detail_normal_map";
                if (entry.Text(material) is { Length: > 0 } name)
                {
                    yield return new AssetReference(entry.Id, material, new Asset("material", "mc/" + name));
                }

                if (entry.Text(normal) is { Length: > 0 } image)
                {
                    yield return new AssetReference(entry.Id, normal, new Asset("image", image));
                }

                int bases = Convert.ToInt32(entry.Fields.GetValueOrDefault(prefix + "numBaseMaterials"));
                for (int i = 1; i <= bases; i++)
                {
                    string baseKey = prefix + "base_material_" + i;
                    string maskKey = $"material{slot}_{first + set - 1}_camo_mask_{i}";
                    if (entry.Text(baseKey) is { Length: > 0 } baseName)
                    {
                        yield return new AssetReference(entry.Id, baseKey, new Asset("material", "mc/" + baseName));
                    }

                    if (entry.Text(maskKey) is { Length: > 0 } mask)
                    {
                        yield return new AssetReference(entry.Id, maskKey, new Asset("image", mask));
                    }
                }
            }
        }
    }

    private static IEnumerable<AssetReference> ModelMaterials(GdtEntry entry)
    {
        var overrides = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string[] tokens = Tokens(entry.Text("skinOverride"));
        if (tokens.Length % 2 != 0)
        {
            throw new InvalidDataException($"Incomplete skinOverride on xmodel '{entry.Name}'.");
        }

        for (int i = 0; i < tokens.Length; i += 2)
        {
            overrides[tokens[i]] = tokens[i + 1];
        }

        foreach (string material in Tokens(entry.Text("materials")))
        {
            if (!overrides.ContainsKey(material))
            {
                yield return new AssetReference(entry.Id, "materials", new Asset("material", "mc/" + material));
            }
        }

        foreach (string material in overrides.Values)
        {
            yield return new AssetReference(entry.Id, "skinOverride", new Asset("material", "mc/" + material));
        }
    }

    private static string[] Tokens(string value)
    {
        string text = value.Replace(@"\r", " ").Replace(@"\n", " ");
        return Regex.Matches(text, @"""[^""]+""|[^\s""]+").Select(match => match.Value.Trim('"')).ToArray();
    }

    private static Dictionary<string, Dictionary<string, string>> LoadTargets()
    {
        using var stream = typeof(GdtReferences).Assembly.GetManifestResourceStream(typeof(GdtReferences), "References.json")!;
        var tables = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string[]>>>(stream)!;
        var targets = new Dictionary<string, Dictionary<string, string>>();

        foreach (var (type, groups) in tables)
        {
            var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var (target, patterns) in groups)
            {
                foreach (string pattern in patterns)
                {
                    fields.Add(pattern, target);
                }
            }

            targets.Add(type, fields);
        }

        return targets;
    }
}
