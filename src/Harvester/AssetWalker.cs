using Harvester.Definitions;
using Harvester.Files;
using Harvester.Gdt;
using Microsoft.VisualBasic.FileIO;

namespace Harvester;

internal sealed class AssetWalker(AssetList lists, GdtDatabase database, FileAssets fileAssets, DefinitionTypes definitionTypes)
{
    private readonly Queue<Asset> _pending   = new();
    private readonly HashSet<Asset> _visited = [];
    private readonly HashSet<Asset> _roots   = [];
    private readonly HashSet<Asset> _ignored = [];
    private readonly HashSet<Asset> _missing = [];

    private readonly Dictionary<Asset, string> _invalid = [];

    private readonly List<SourceFile> _files             = [];
    private readonly List<SourceFile> _missingFiles      = [];
    private readonly List<MissingShader> _missingShaders = [];
    private readonly List<AssetReference> _references    = [];
    private readonly List<FileReference> _fileReferences = [];
    private readonly Dictionary<long, GdtEntry> _entries = [];
    private readonly Dictionary<long, GdtEntry> _layouts = [];
    private readonly Dictionary<Asset, long> _entryIds   = [];

    private readonly Dictionary<Asset, List<Asset>> _fileTargets      = [];
    private readonly Dictionary<long, List<Asset>> _definitionTargets = [];

    public Resolution Walk(IEnumerable<string> lines)
    {
        foreach (var root in lists.Read(lines))
        {
            _roots.Add(root);
            _pending.Enqueue(root);
            while (_pending.TryDequeue(out var asset))
            {
                if (_visited.Add(asset))
                {
                    TryVisit(asset);
                }
            }
        }

        _files.AddRange(lists.Packages.Distinct());
        foreach (var layout in _layouts.Values)
        {
            AddWithParents(layout);
        }

        var required = FindRequired();
        var optional = _missing.Except(required).ToHashSet();
        _missing.ExceptWith(optional);
        foreach (var file in _missingFiles)
        {
            if (required.Contains(file.Owner))
            {
                _files.Add(file);
            }
            else
            {
                optional.Add(file.Owner);
            }
        }

        return new Resolution(ReadSources(), _references, _files, _ignored, _missing, optional)
        {
            FileReferences = _fileReferences.Distinct().ToArray(),
            Invalid        = _invalid,
            MissingShaders = _missingShaders,
            SkippedLines   = lists.Skipped.Distinct().ToArray()
        };
    }

    private void TryVisit(Asset asset)
    {
        try
        {
            Visit(asset);
        }
        catch (Exception error) when (error is IOException or InvalidDataException or MalformedLineException or ArgumentException)
        {
            _invalid.Add(asset, error.Message);
        }
    }

    private void Visit(Asset asset)
    {
        if (lists.IsIgnored(asset))
        {
            _ignored.Add(asset);
            return;
        }

        var fileAsset = fileAssets.Find(asset.Type);
        if (fileAsset is { IsFallback: false } && fileAsset.FindPath(asset) is { } path)
        {
            VisitFile(asset, fileAsset, path);
        }
        else if (database.FindEntry(asset, lists.BundleTypes) is { } entry)
        {
            VisitEntry(asset, entry);
        }
        else if (fileAsset is { IsFallback: true } && fileAsset.FindPath(asset) is { } fallback)
        {
            VisitFile(asset, fileAsset, fallback);
        }
        else
        {
            var destination = lists.IsShipped(asset) ? _ignored : _missing;
            destination.Add(asset);
        }
    }

    private void VisitFile(Asset asset, FileAsset fileAsset, string path)
    {
        var root = new SourceFile(asset, path, true);
        if (!File.Exists(path))
        {
            if (lists.IsShipped(asset))
            {
                _ignored.Add(asset);
            }
            else
            {
                _missingFiles.Add(root);
            }

            return;
        }

        var references = new List<FileReference>();
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var linked = new Queue<SourceFile>();
        linked.Enqueue(root);
        while (linked.TryDequeue(out var file))
        {
            if (!visited.Add(file.Path))
            {
                continue;
            }

            if (file.RequiresParsing && File.Exists(file.Path) && fileAsset.Read(file, references, linked))
            {
                file = file with { RequiresParsing = false };
            }

            _files.Add(file);
        }

        var targets = AddFileReferences(asset, references);
        if (targets.Count > 0)
        {
            _fileTargets.Add(asset, targets);
        }
    }

    private void VisitEntry(Asset asset, GdtEntry entry)
    {
        var added = AddWithParents(entry);
        _entryIds.Add(asset, entry.Id);
        if (!definitionTypes.Find(entry.Gdf).ReadsParents)
        {
            added = [entry];
        }

        foreach (var item in added)
        {
            var owner = item.Id == entry.Id ? asset : new Asset(item.Gdf, item.Name);
            var contents = definitionTypes.Find(item.Gdf).Read(owner, item);
            _files.AddRange(contents.Files);
            _missingFiles.AddRange(contents.MissingFiles);
            _missingShaders.AddRange(contents.MissingShaders);
            if (contents.Package != null)
            {
                lists.Include(owner, contents.Package);
            }

            if (contents.IsMissing)
            {
                _missing.Add(owner);
            }

            if (contents.Layout != null)
            {
                _layouts.TryAdd(contents.Layout.Id, contents.Layout);
            }

            var targets = AddFileReferences(owner, contents.FileReferences);
            if (targets.Count > 0)
            {
                _definitionTargets.Add(item.Id, targets);
            }

            foreach (var reference in contents.References)
            {
                _references.Add(reference);
                if (!reference.IsSourceOnly)
                {
                    _pending.Enqueue(reference.Target);
                }
            }
        }
    }

    private List<Asset> AddFileReferences(Asset owner, List<FileReference> references)
    {
        var required = new List<Asset>();
        foreach (var reference in references)
        {
            _fileReferences.Add(reference with { Owner = owner });
            _pending.Enqueue(reference.Target);
            if (!reference.IsOptional)
            {
                required.Add(reference.Target);
            }
        }

        return required;
    }

    private IReadOnlyList<GdtEntry> AddWithParents(GdtEntry entry)
    {
        var added = new List<GdtEntry>();
        while (!_entries.ContainsKey(entry.Id))
        {
            added.Add(entry);
            if (entry.ParentId is not long id || _entries.ContainsKey(id))
            {
                break;
            }

            entry = database.FindEntry(id) ?? throw new InvalidDataException($"Missing GDT parent {id} for '{entry.Name}'.");
        }

        foreach (var item in added)
        {
            _entries.Add(item.Id, item);
        }

        return added;
    }

    private HashSet<Asset> FindRequired()
    {
        var gdtTargets = _references.ToLookup(reference => reference.EntryId);
        var visitedEntries = new HashSet<long>();
        var required = new HashSet<Asset>();
        var pending = new Queue<Asset>(_roots);
        while (pending.TryDequeue(out var asset))
        {
            if (!required.Add(asset))
            {
                continue;
            }

            foreach (var target in _fileTargets.GetValueOrDefault(asset, []))
            {
                pending.Enqueue(target);
            }

            if (!_entryIds.TryGetValue(asset, out long id))
            {
                continue;
            }

            while (visitedEntries.Add(id))
            {
                var entry = _entries[id];
                foreach (var target in _definitionTargets.GetValueOrDefault(id, []))
                {
                    pending.Enqueue(target);
                }

                var definition = definitionTypes.Find(entry.Gdf);
                foreach (var reference in gdtTargets[id])
                {
                    if (!reference.IsSourceOnly && !reference.IsOptional && !definition.IsOptional(reference.Target))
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

    private IReadOnlyList<GdtSource> ReadSources()
    {
        var sources = new List<GdtSource>(_entries.Count);
        foreach (var group in _entries.Values.GroupBy(entry => entry.SourcePath, StringComparer.OrdinalIgnoreCase))
        {
            foreach (var source in GdtSource.Read(group.Key, group))
            {
                if (source.Entry.ParentId is long id && _entries[id].Name != source.ParentName)
                {
                    throw new InvalidDataException($"Parent mismatch at {group.Key}:{source.StartLine}. Refresh GDTDB.");
                }

                sources.Add(source);
            }
        }

        return sources;
    }
}
