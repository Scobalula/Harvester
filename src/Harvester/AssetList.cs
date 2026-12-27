namespace Harvester;

internal sealed class AssetList(string sdk, string project, string language)
{
    private readonly HashSet<string> _ignoredTypes = [];
    private readonly HashSet<Asset> _ignored       = [];
    private readonly HashSet<Asset> _shipped       = [];
    private readonly ZoneSources _zones            = new(sdk, project);

    private readonly SortedSet<string> _bundleTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "scriptbundle"
    };

    public IReadOnlySet<string> BundleTypes => _bundleTypes;
    public IReadOnlyList<SourceFile> Packages => _zones.Packages;

    public IEnumerable<Asset> Read(IEnumerable<string> lines)
    {
        string defaults = Path.Combine(sdk, "share", "zone_source", "default.class");
        if (File.Exists(defaults))
        {
            foreach (string line in File.ReadLines(defaults))
            {
                string declaration = line.TrimStart();
                if (declaration.StartsWith(">scriptbundle,", StringComparison.OrdinalIgnoreCase))
                {
                    _bundleTypes.Add(declaration.Split(',')[1].Trim().ToLowerInvariant());
                }
            }
        }

        foreach (string line in _zones.Expand(lines).Concat(_zones.ReadQueued()))
        {
            string[] parts = line.Split(',', StringSplitOptions.TrimEntries);
            if (parts[0].StartsWith('>') && !parts[0].Equals(">scriptbundle", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (parts.Length < 2 || parts.Take(2).Any(string.IsNullOrEmpty))
            {
                throw new FormatException($"Expected type,name for '{line}'.");
            }

            string type = parts[0].ToLowerInvariant();
            string name = parts[1];
            switch (type)
            {
                case ">scriptbundle":
                    _bundleTypes.Add(name.ToLowerInvariant());
                    break;
                case "ignore":
                case "ignore_permanent":
                case "ignore_missing_shipped":
                    if (name.Equals("core_dev", StringComparison.OrdinalIgnoreCase) && type == "ignore")
                    {
                        throw new FormatException("The linker does not allow ignoring core_dev.");
                    }

                    Load(name, type == "ignore_missing_shipped" ? _shipped : _ignored);
                    break;
                case "ignore_type":
                case "ignore_type_nostub":
                    _ignoredTypes.UnionWith(name.ToLowerInvariant().Split('|', StringSplitOptions.TrimEntries));
                    break;
                case "depend":
                case "ignore_patch":
                case "ignore_deps":
                case "includeoverlay":
                case "csdef":
                case "footstepdef":
                    break;
                default:
                    yield return new Asset(type, name);
                    break;
            }
        }
    }

    public void Include(Asset owner, string package)
    {
        _zones.Queue(owner, package);
    }

    public bool IsIgnored(Asset asset)
    {
        return Contains(_ignored, asset) || _ignoredTypes.Contains(asset.Type) || (BundleTypes.Contains(asset.Type) && _ignoredTypes.Contains("scriptbundle"));
    }

    public bool IsShipped(Asset asset)
    {
        return Contains(_shipped, asset);
    }

    private bool Contains(HashSet<Asset> list, Asset asset)
    {
        return list.Contains(asset) || (BundleTypes.Contains(asset.Type) && list.Contains(new Asset("scriptbundle", asset.Name)));
    }

    private void Load(string zone, HashSet<Asset> target)
    {
        foreach (string locale in new[] { language, "all" }.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            foreach (string root in new[] { project, sdk })
            {
                string path = Path.Combine(root, "zone_source", locale, "assetlist", zone + ".csv");
                if (!File.Exists(path))
                {
                    continue;
                }

                foreach (string line in File.ReadLines(path))
                {
                    if (line.TrimStart().StartsWith("//", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    string[] parts = line.Split(',', 2, StringSplitOptions.TrimEntries);
                    if (parts.Length == 2 && parts.All(part => part.Length > 0))
                    {
                        target.Add(new Asset(parts[0], parts[1]));
                    }
                }

                return;
            }
        }

        throw new FileNotFoundException($"Cannot find the asset list for '{zone}'.");
    }
}
