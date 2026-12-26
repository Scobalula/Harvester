using System.Text.Json;

namespace Harvester.Gdt;

internal sealed class GdtReferences(string sdk, GdtDatabase database, IReadOnlySet<string> bundleTypes)
{
    private static readonly Dictionary<string, Dictionary<string, string>> Targets = LoadTargets();
    private readonly MaterialTextures _textures = new(sdk);
    private readonly BundleReferences _bundles  = new(database);

    public IEnumerable<AssetReference> Read(GdtEntry entry)
    {
        string type = GdtDatabase.WeaponTypes.Contains(entry.Gdf) ? "weapon" : entry.Gdf;
        foreach (var reference in ReadFields(entry, type))
        {
            yield return reference;
        }

        if (type == "weapon")
        {
            var emptyVariant = entry.Fields.FirstOrDefault(field => field.Key.StartsWith("acv_", StringComparison.OrdinalIgnoreCase) && field.Value is "");
            if (emptyVariant.Key != null)
            {
                yield return new AssetReference(entry.Id, emptyVariant.Key, new Asset("attachmentcosmeticvariant", "defaultattachmentcosmeticvariant"));
            }

            if (entry.Number("bShowModelInEachHand") != 0 && entry.Number("customBool4") != 0 && entry.Text("worldModel") is { Length: > 0 } model)
            {
                yield return new AssetReference(entry.Id, "worldModel", new Asset("xmodel", model + "_left"));
            }
        }

        IEnumerable<AssetReference> additional = type switch
        {
            "xmodel" => ModelMaterials(entry),
            "lightdescription" => LightReferences(entry),
            "weaponcamo" => CamoMaterials(entry),
            "weaponcamotable" => CamoTables(entry),
            _ => []
        };

        foreach (var reference in additional)
        {
            yield return reference;
        }
    }

    private static IEnumerable<AssetReference> LightReferences(GdtEntry entry)
    {
        string field = entry.Text("def").Length > 0 ? "def" : "lightDefName";
        string name = entry.Text(field);
        if (LightCookie.IsUsed(entry.Text("PRIMARY_TYPE"), name))
        {
            yield return new AssetReference(entry.Id, field, new Asset("light", name));
        }
    }

    private IEnumerable<AssetReference> ReadFields(GdtEntry entry, string type)
    {
        bool bundle    = type == "scriptbundle" || bundleTypes.Contains(type);
        bool animation = type is "xcam" or "xanim" or "sanim";
        Targets.TryGetValue(type, out var fields);
        if (fields == null && !bundle && !animation)
        {
            yield break;
        }

        foreach (var (key, value) in entry.Fields)
        {
            if (value is not string text || string.IsNullOrWhiteSpace(text))
            {
                continue;
            }

            string pattern = GdtField.Pattern(key, out int firstIndex);
            string? target = fields?.GetValueOrDefault(pattern);
            if (animation && target == null && !text.Equals("None", StringComparison.OrdinalIgnoreCase))
            {
                target = GdtField.NoteTarget(entry, key);
            }

            if (bundle && target == null && text != "0")
            {
                target = _bundles.Target(key, text);
            }

            if (target == null || !GdtField.IsActive(entry, key, pattern, firstIndex))
            {
                continue;
            }

            if (type == "material" && target == "image" && !_textures.Uses(entry.Text("materialType"), key))
            {
                continue;
            }

            if (target == "weapon" && type == "aitype")
            {
                text = text.Split('+')[0];
            }
            else if (target == "weapon" && pattern is "altweapon" or "dualwieldweapon" or "splitweapon")
            {
                if (HasMode(entry.Name) && !HasMode(text))
                {
                    text += entry.Name[^3..];
                }
            }
            else if (target == "material" && type is "customizationcolor" or "duprenderbundle")
            {
                text = "mc/" + text;
            }
            else if (target == "material" && type is "beam" or "flametable" or "laser" or "tracer")
            {
                text = "el/" + text;
            }

            yield return new AssetReference(entry.Id, key, new Asset(target, text));
        }
    }

    private static IEnumerable<AssetReference> CamoTables(GdtEntry entry)
    {
        int count = entry.Number("numCamoTables");
        for (int i = 1; i <= count; i++)
        {
            string key = $"table_{i:00}_name";
            if (entry.Text(key) is { Length: > 0 } name)
            {
                yield return new AssetReference(entry.Id, key, new Asset("weaponcamo", name));
            }
        }
    }

    private static IEnumerable<AssetReference> CamoMaterials(GdtEntry entry)
    {
        int first = entry.Number("baseIndex");
        int count = entry.Number("numCamos");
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

                int bases = entry.Number(prefix + "numBaseMaterials");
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

    private static bool HasMode(string value)
    {
        return value.Length >= 3 && value[^3..].ToLowerInvariant() is "_mp" or "_cp" or "_zm";
    }

    private static string[] Tokens(string value)
    {
        string text = value.Replace(@"\r", " ").Replace(@"\n", " ");
        var tokens = new SourceTokens(text, "");
        var values = new List<string>();
        while (tokens.MoveNext())
        {
            values.Add(tokens.Value);
        }

        return values.ToArray();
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
