using Harvester.Gdt;

namespace Harvester;

/// <summary>
/// Resolves linker asset requests against the installed SDK and project.
/// </summary>
public sealed class AssetResolver
{
    private readonly string _sdk;
    private readonly string _project;
    private readonly string _language;

    /// <summary>
    /// Sets the source locations used for asset and ignore list lookups.
    /// </summary>
    /// <param name="sdk">The SDK installation directory.</param>
    /// <param name="project">The mod or usermap directory.</param>
    /// <param name="language">The asset list language, or all for a nonlocalized request.</param>
    public AssetResolver(string sdk, string project, string language)
    {
        _sdk      = Path.GetFullPath(sdk);
        _project  = Path.GetFullPath(project);
        _language = language;
    }

    /// <summary>
    /// Resolves assets and their dependencies without modifying the SDK.
    /// </summary>
    /// <param name="lines">Linker type,name entries and ignore directives in processing order.</param>
    /// <returns>The selected definitions, source files and unresolved requests.</returns>
    public Resolution Resolve(IEnumerable<string> lines)
    {
        using var database = new GdtDatabase(Path.Combine(_sdk, "gdtdb", "gdt.db"));
        var lists        = new AssetList(_sdk, _project, _language);
        var sources      = new AssetSources(_sdk, _project, _language);
        var techniques   = new MaterialTechniques(_sdk, _project);
        var fields       = new GdtReferences(techniques, database, lists.BundleTypes);
        var dependencies = new FileDependencies(_sdk, _project, sources, database);
        var models       = new ModelReferences(sources, database);
        var animations   = new AnimationReferences(_sdk);
        var cameras      = new CameraReferences(_sdk);
        var siege        = new SiegeAnimationSources(_sdk, database);

        var visited  = new HashSet<Asset>();
        var missing  = new HashSet<Asset>();
        var ignored  = new HashSet<Asset>();
        var roots    = new HashSet<Asset>();

        var entries           = new Dictionary<long, GdtEntry>();
        var entryIds          = new Dictionary<Asset, long>();
        var references        = new List<AssetReference>();
        var fileReferences    = new List<FileReference>();
        var fileTargets       = new Dictionary<Asset, List<Asset>>();
        var definitionTargets = new Dictionary<long, List<Asset>>();
        var files             = new List<SourceFile>();
        var missingSources    = new List<SourceFile>();
        var pending           = new Queue<Asset>();
        var layouts           = new Dictionary<long, GdtEntry>();
        var techsets          = new HashSet<Asset>();

        foreach (Asset root in lists.Read(lines))
        {
            roots.Add(root);
            pending.Enqueue(root);
            while (pending.TryDequeue(out var asset))
            {
                if (!visited.Add(asset))
                {
                    continue;
                }

                if (lists.IsIgnored(asset))
                {
                    ignored.Add(asset);
                    continue;
                }

                var file = sources.FindFileAsset(asset);
                var entry = file == null ? database.FindEntry(asset, lists.BundleTypes) : null;
                if (file == null && entry == null && asset.Type == "lightdescription")
                {
                    file = dependencies.FindEmbeddedLight(asset);
                }

                if (file != null)
                {
                    if (!File.Exists(file.Path))
                    {
                        if (lists.IsShipped(asset))
                        {
                            ignored.Add(asset);
                        }
                        else
                        {
                            missingSources.Add(file);
                        }
                    }
                    else
                    {
                        int firstReference = fileReferences.Count;
                        ReadFiles(dependencies, file, files, fileReferences);
                        var targets = QueueFileReferences(asset, pending, fileReferences, firstReference);
                        if (targets.Count > 0)
                        {
                            fileTargets.Add(asset, targets);
                        }
                    }

                    continue;
                }

                if (entry == null)
                {
                    var destination = lists.IsShipped(asset) ? ignored : missing;
                    destination.Add(asset);
                    continue;
                }

                entryIds.Add(asset, entry.Id);
                if (entry.Gdf == "xcam")
                {
                    if (string.IsNullOrWhiteSpace(entry.Text("filename")))
                    {
                        missing.Add(asset);
                    }
                    else
                    {
                        QueueGdtReferences(pending, references, cameras.Read(asset, entry, files));
                    }
                }
                else if (entry.Gdf == "sanim")
                {
                    var layout = siege.Read(asset, entry, files, missingSources, references);
                    if (layout == null || string.IsNullOrWhiteSpace(layout.Text("filename")) || string.IsNullOrWhiteSpace(entry.Text("animationFile")))
                    {
                        missing.Add(asset);
                    }

                    if (layout != null)
                    {
                        layouts.TryAdd(layout.Id, layout);
                    }
                }

                foreach (var definition in WithParents(database, entry, entries))
                {
                    if (definition.Gdf is "xcam" or "sanim")
                    {
                        continue;
                    }

                    var owner = definition.Id == entry.Id ? asset : new Asset(definition.Gdf, definition.Name);
                    int firstReference = fileReferences.Count;
                    bool useDeclaredMaterials = false;
                    IReadOnlyList<AssetReference> additionalReferences = [];
                    if (definition.Gdf == "xmodel")
                    {
                        useDeclaredMaterials = !models.Read(owner, definition, files, fileReferences);
                    }
                    else if (definition.Gdf == "xanim")
                    {
                        additionalReferences = animations.Read(owner, definition, files, fileReferences);
                    }
                    else
                    {
                        files.AddRange(sources.Read(owner, definition));
                        if (definition.Text("csvInclude") is { Length: > 0 } package)
                        {
                            lists.Include(owner, package);
                        }
                    }

                    if (definition.Gdf == "material" && definition.Text("materialType") is { Length: > 0 } materialType)
                    {
                        var techset = new Asset("techset", materialType);
                        if (techsets.Add(techset))
                        {
                            files.AddRange(techniques.Find(materialType).Files.Select(path => new SourceFile(techset, path, false)));
                        }
                    }

                    if (firstReference < fileReferences.Count)
                    {
                        var targets = QueueFileReferences(owner, pending, fileReferences, firstReference);
                        if (targets.Count > 0)
                        {
                            definitionTargets.Add(definition.Id, targets);
                        }
                    }

                    QueueGdtReferences(pending, references, fields.Read(definition, useDeclaredMaterials).Concat(additionalReferences));
                }
            }
        }

        files.AddRange(lists.Packages.Distinct());
        foreach (var layout in layouts.Values)
        {
            WithParents(database, layout, entries);
        }

        var required = RequiredAssets(roots, fileTargets, definitionTargets, entryIds, entries, references);
        var optional = missing.Except(required).ToHashSet();
        missing.ExceptWith(optional);
        foreach (var file in missingSources)
        {
            if (required.Contains(file.Owner))
            {
                files.Add(file);
            }
            else
            {
                optional.Add(file.Owner);
            }
        }

        return new Resolution(ReadDefinitions(entries), references, files, ignored, missing, optional)
        {
            FileReferences = fileReferences.Distinct().ToArray()
        };
    }

    private static void QueueGdtReferences(Queue<Asset> pending, List<AssetReference> references, IEnumerable<AssetReference> found)
    {
        foreach (var reference in found)
        {
            references.Add(reference);
            pending.Enqueue(reference.Target);
        }
    }

    private static List<Asset> QueueFileReferences(Asset owner, Queue<Asset> pending, List<FileReference> references, int start)
    {
        var required = new List<Asset>();
        for (int i = start; i < references.Count; i++)
        {
            var reference = references[i] with { Owner = owner };
            references[i] = reference;
            pending.Enqueue(reference.Target);
            if (!reference.IsOptional)
            {
                required.Add(reference.Target);
            }
        }

        return required;
    }

    private static HashSet<Asset> RequiredAssets(HashSet<Asset> roots, Dictionary<Asset, List<Asset>> fileTargets, Dictionary<long, List<Asset>> definitionTargets, Dictionary<Asset, long> entryIds, Dictionary<long, GdtEntry> entries, List<AssetReference> references)
    {
        var gdtTargets = references.ToLookup(reference => reference.EntryId);
        var visitedEntries = new HashSet<long>();
        var required = new HashSet<Asset>();
        var pending = new Queue<Asset>(roots);
        while (pending.TryDequeue(out var asset))
        {
            if (!required.Add(asset))
            {
                continue;
            }

            if (fileTargets.TryGetValue(asset, out var targets))
            {
                foreach (var target in targets)
                {
                    pending.Enqueue(target);
                }
            }

            if (!entryIds.TryGetValue(asset, out long id))
            {
                continue;
            }

            while (visitedEntries.Add(id))
            {
                var entry = entries[id];
                if (definitionTargets.TryGetValue(id, out var targetsFromFiles))
                {
                    foreach (var target in targetsFromFiles)
                    {
                        pending.Enqueue(target);
                    }
                }

                foreach (var reference in gdtTargets[id])
                {
                    string type = reference.Target.Type;
                    bool optionalCamo = entry.Gdf == "weaponcamo" && type is "material" or "image";
                    bool optionalEffect = type == "fx" && (GdtDatabase.WeaponTypes.Contains(entry.Gdf) || entry.Gdf is "attachment" or "attachmentunique");
                    bool optionalCookie = entry.Gdf == "lightdescription" && type == "light";
                    if (!reference.IsSourceOnly && !reference.IsOptional && !optionalCamo && !optionalEffect && !optionalCookie)
                    {
                        pending.Enqueue(reference.Target);
                    }
                }

                if (entry.ParentId is not long parent)
                {
                    break;
                }

                id = parent;
            }
        }

        return required;
    }

    private static void ReadFiles(FileDependencies dependencies, SourceFile root, List<SourceFile> files, List<FileReference> references)
    {
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var linked = new Queue<SourceFile>();
        linked.Enqueue(root);
        while (linked.TryDequeue(out var file))
        {
            if (!visited.Add(file.Path))
            {
                continue;
            }

            if (file.RequiresParsing && File.Exists(file.Path) && dependencies.Read(file, references, linked))
            {
                file = file with { RequiresParsing = false };
            }

            files.Add(file);
        }
    }

    private static IReadOnlyList<GdtSource> ReadDefinitions(Dictionary<long, GdtEntry> entries)
    {
        var definitions = new List<GdtSource>(entries.Count);
        foreach (var group in entries.Values.GroupBy(entry => entry.SourcePath, StringComparer.OrdinalIgnoreCase))
        {
            foreach (var source in GdtSource.Read(group.Key, group))
            {
                if (source.Entry.ParentId is long id && entries[id].Name != source.ParentName)
                {
                    throw new InvalidDataException($"Parent mismatch at {group.Key}:{source.StartLine}. Refresh GDTDB.");
                }

                definitions.Add(source);
            }
        }

        return definitions;
    }

    private static IReadOnlyList<GdtEntry> WithParents(GdtDatabase database, GdtEntry entry, Dictionary<long, GdtEntry> entries)
    {
        var added = new List<GdtEntry>();
        while (entries.TryAdd(entry.Id, entry))
        {
            added.Add(entry);
            if (entry.ParentId is not long id || entries.ContainsKey(id))
            {
                break;
            }

            entry = database.FindEntry(id) ?? throw new InvalidDataException($"Missing GDT parent {id} for '{entry.Name}'.");
        }

        return added;
    }
}
