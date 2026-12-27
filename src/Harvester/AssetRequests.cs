namespace Harvester;

/// <summary>
/// Turns assets, packages and asset lists given by a user into zone lines.
/// </summary>
/// <param name="sdk">The SDK installation directory.</param>
/// <param name="project">The mod or usermap directory.</param>
public sealed class AssetRequests(string sdk, string project)
{
    private const string PackageExtension = ".zpkg";
    private const string ListExtension    = ".txt";

    private readonly string[] _folders = [Path.Combine(project, "zone_source"), Path.Combine(sdk, "share", "zone_source")];

    /// <summary>
    /// The zone class packages are linked with.
    /// </summary>
    public const string PackageClass = "zm_mod_level";

    /// <summary>
    /// Reads the assets to export.
    /// </summary>
    /// <param name="assets">Assets as type,name, .zpkg packages or .txt lists of assets.</param>
    /// <param name="zoneClass">The zone class that supplies the ignore lists, or null to only use one for packages and lists.</param>
    /// <returns>The zone lines to resolve.</returns>
    public IReadOnlyList<string> Read(IEnumerable<string> assets, string? zoneClass)
    {
        var requests = new List<string>();
        foreach (string asset in assets)
        {
            if (asset.EndsWith(PackageExtension, StringComparison.OrdinalIgnoreCase))
            {
                requests.Add($"include,{FindPackage(asset)}");
            }
            else if (IsList(asset))
            {
                requests.Add($"#include \"{Path.GetFullPath(asset)}\"");
            }
            else
            {
                requests.Add(asset);
            }
        }

        if (zoneClass == null && requests.Any(request => request.StartsWith("include,", StringComparison.OrdinalIgnoreCase) || request.StartsWith('#')))
        {
            zoneClass = PackageClass;
        }

        if (zoneClass != null)
        {
            requests.Insert(0, $">class,{zoneClass}");
        }

        return requests;
    }

    /// <summary>
    /// Splits assets into packs. Assets with the same file name go together and directives apply to every pack.
    /// </summary>
    /// <param name="assets">Assets as type,name, .zpkg packages or .txt lists of assets.</param>
    /// <returns>The assets of each pack by its name.</returns>
    public static IReadOnlyDictionary<string, IReadOnlyList<string>> Separate(IEnumerable<string> assets)
    {
        var kinds      = assets.ToLookup(IsDirective);
        var directives = kinds[true].ToList();
        return kinds[false].GroupBy(GetPackName, StringComparer.OrdinalIgnoreCase).ToDictionary(group => group.Key, IReadOnlyList<string> (group) => [.. directives, .. group], StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Checks if text is the path of an asset list.
    /// </summary>
    /// <param name="asset">The text given by the user.</param>
    /// <returns>Whether it is a .txt file.</returns>
    public static bool IsList(string asset)
    {
        return !asset.Contains(',') && asset.EndsWith(ListExtension, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsDirective(string asset)
    {
        return asset.StartsWith('>') || asset.StartsWith('#') || asset.StartsWith("ignore,", StringComparison.OrdinalIgnoreCase) || asset.StartsWith("ignore_", StringComparison.OrdinalIgnoreCase);
    }

    private static string GetPackName(string asset)
    {
        return Path.GetFileNameWithoutExtension(asset[(asset.IndexOf(',') + 1)..]);
    }

    private string FindPackage(string name)
    {
        if (_folders.Any(folder => File.Exists(Path.GetFullPath(name, folder))))
        {
            return Path.ChangeExtension(name, null);
        }

        var matches = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string folder in _folders.Where(Directory.Exists))
        {
            matches.UnionWith(Directory.EnumerateFiles(folder, "*" + PackageExtension, SearchOption.AllDirectories).Select(path => Path.GetRelativePath(folder, path)).Where(path => Path.GetFileName(path).Equals(name, StringComparison.OrdinalIgnoreCase)));
        }

        if (matches.Count == 0)
        {
            throw new FileNotFoundException($"Cannot find the package '{name}' in zone_source.");
        }

        if (matches.Count > 1)
        {
            throw new FormatException($"There is more than one '{name}'. Use one of: {string.Join(", ", matches)}");
        }

        return Path.ChangeExtension(matches.First(), null);
    }
}
