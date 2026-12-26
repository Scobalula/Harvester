using Harvester.Gdt;

namespace Harvester;

internal sealed class ModelReferences(AssetSources sources, GdtDatabase database)
{
    private readonly Dictionary<string, ModelExportMaterials?> _exports = new(StringComparer.OrdinalIgnoreCase);

    public bool Read(Asset owner, GdtEntry entry, List<SourceFile> files, List<FileReference> references)
    {
        var overrides = ReadOverrides(entry);
        var seenFiles = new HashSet<SourceFile>();
        bool readExport = false;
        bool incomplete = false;
        foreach (var source in sources.ReadModel(owner, entry))
        {
            var file = source.File;
            if (!file.RequiresParsing)
            {
                if (seenFiles.Add(file))
                {
                    files.Add(file);
                }

                continue;
            }

            if (source.Field == "CollisionMap")
            {
                if (File.Exists(file.Path))
                {
                    foreach (string material in CollisionMapMaterials.Read(file.Path).Distinct(StringComparer.OrdinalIgnoreCase))
                    {
                        references.Add(new FileReference(file.Path, source.Field, new Asset("material", material), true));
                    }

                    file = file with { RequiresParsing = false };
                }
            }
            else if (File.Exists(file.Path) && GetExport(file.Path) is { } export)
            {
                foreach (string material in export.Regular)
                {
                    AddExportMaterial(references, file.Path, source.Field, "mc/", overrides.GetValueOrDefault(material, material));
                }

                bool collisionOnly = source.Field is "BulletCollisionFile" or "BulletCollisionLOD";
                foreach (string material in export.Siege)
                {
                    string selected = overrides.GetValueOrDefault(material, material);
                    if (!collisionOnly)
                    {
                        AddExportMaterial(references, file.Path, source.Field, "mcs/", selected);
                    }

                    if (source.UsesCollisionMaterials)
                    {
                        AddExportMaterial(references, file.Path, source.Field, "mc/", selected);
                    }
                }

                readExport = true;
                file = file with { RequiresParsing = false };
            }
            else
            {
                incomplete = true;
            }

            if (seenFiles.Add(file))
            {
                files.Add(file);
            }
        }

        return readExport && !incomplete;
    }

    public static IEnumerable<AssetReference> ReadDeclaredMaterials(GdtEntry entry)
    {
        var overrides = ReadOverrides(entry);
        foreach (string material in ReadNames(entry.Text("materials")))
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

    private ModelExportMaterials? GetExport(string path)
    {
        if (!_exports.TryGetValue(path, out var export))
        {
            try
            {
                export = ModelExportMaterials.Read(path);
            }
            catch (InvalidDataException error)
            {
                throw new InvalidDataException($"Cannot read XModel export '{path}'. {error.Message}", error);
            }

            _exports.Add(path, export);
        }

        return export;
    }

    private void AddExportMaterial(List<FileReference> references, string path, string field, string prefix, string material)
    {
        int separator = material.IndexOfAny(['\\', '\r', '\n']);
        string name = (separator < 0 ? material : material[..separator]).Trim().ToLowerInvariant();
        bool exists = name.Length > 0 && database.Contains("material", name);
        if (name.Length > 0)
        {
            references.Add(new FileReference(path, field, new Asset("material", prefix + name), !exists));
        }

        if (!exists)
        {
            references.Add(new FileReference(path, field, new Asset("material", prefix + "$default"), false));
        }
    }

    private static Dictionary<string, string> ReadOverrides(GdtEntry entry)
    {
        var overrides = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string[] names = ReadNames(entry.Text("skinOverride")).ToArray();
        if (names.Length % 2 != 0)
        {
            throw new InvalidDataException($"Incomplete skinOverride on xmodel '{entry.Name}'.");
        }

        for (int i = 0; i < names.Length; i += 2)
        {
            overrides[names[i]] = names[i + 1];
        }

        return overrides;
    }

    private static IEnumerable<string> ReadNames(string value)
    {
        var tokens = new SourceTokens(value.Replace(@"\r", " ").Replace(@"\n", " "), "");
        while (tokens.MoveNext())
        {
            yield return tokens.Value;
        }
    }
}
