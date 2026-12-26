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
    /// Resolves assets and their GDT dependencies without modifying the SDK.
    /// </summary>
    /// <param name="lines">Linker type,name entries and ignore directives in processing order.</param>
    /// <returns>The selected definitions, source files and unresolved requests.</returns>
    public Resolution Resolve(IEnumerable<string> lines)
    {
        using var database = new GdtDatabase(Path.Combine(_sdk, "gdtdb", "gdt.db"));
        var lists   = new AssetList(_sdk, _project, _language);
        var sources = new AssetSources(_sdk, _project);
        var fields  = new GdtReferences(_sdk, database, lists.BundleTypes);

        var visited  = new HashSet<Asset>();
        var missing  = new HashSet<Asset>();
        var ignored  = new HashSet<Asset>();
        var required = new HashSet<Asset>();

        var entries    = new Dictionary<long, GdtEntry>();
        var references = new List<AssetReference>();
        var files      = new List<SourceFile>();
        var pending    = new Queue<Asset>();

        foreach (Asset root in lists.Read(lines))
        {
            required.Add(root);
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

                if (sources.FindFileAsset(asset) is { } file)
                {
                    if (lists.IsShipped(asset) && !File.Exists(file.Path))
                    {
                        ignored.Add(asset);
                    }
                    else
                    {
                        files.Add(file);
                    }

                    continue;
                }

                var entry = database.FindEntry(asset, lists.BundleTypes);
                if (entry == null)
                {
                    var destination = lists.IsShipped(asset) ? ignored : missing;
                    destination.Add(asset);
                    continue;
                }

                foreach (var definition in WithParents(database, entry, entries))
                {
                    var owner = definition.Id == entry.Id ? asset : new Asset(definition.Gdf, definition.Name);
                    files.AddRange(sources.Read(owner, definition));
                    foreach (var reference in fields.Read(definition))
                    {
                        if (definition.Gdf != "weaponcamo" || reference.Target.Type is not ("material" or "image"))
                        {
                            required.Add(reference.Target);
                        }

                        references.Add(reference);
                        pending.Enqueue(reference.Target);
                    }
                }
            }
        }

        var optional = missing.Except(required).ToHashSet();
        missing.ExceptWith(optional);
        return new Resolution(ReadDefinitions(entries), references, files, ignored, missing, optional);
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

    private static IEnumerable<GdtEntry> WithParents(GdtDatabase database, GdtEntry entry, Dictionary<long, GdtEntry> entries)
    {
        while (entries.TryAdd(entry.Id, entry))
        {
            yield return entry;
            if (entry.ParentId is not long id || entries.ContainsKey(id))
            {
                yield break;
            }

            entry = database.FindEntry(id) ?? throw new InvalidDataException($"Missing GDT parent {id} for '{entry.Name}'.");
        }
    }
}
