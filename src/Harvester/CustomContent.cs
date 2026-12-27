using Harvester.Gdt;
using Harvester.Stock;

namespace Harvester;

/// <summary>
/// Finds custom content in the SDK that can be exported.
/// </summary>
/// <param name="sdk">The SDK installation directory.</param>
/// <param name="catalogue">The catalogue of shipped content.</param>
public sealed class CustomContent(string sdk, StockCatalogue catalogue)
{
    private static readonly string[] MainTypes = ["weapon", "xmodel", "fx", "aitype", "character", "vehicle", "weaponcamo", "xanim", "material"];

    /// <summary>
    /// Finds packages in zone_source.
    /// </summary>
    /// <returns>The package paths inside zone_source.</returns>
    public IReadOnlyList<string> FindPackages()
    {
        return FindFiles(Path.Combine(sdk, "share", "zone_source"), "*.zpkg");
    }

    /// <summary>
    /// Finds sound alias files.
    /// </summary>
    /// <returns>The alias paths inside sound\aliases.</returns>
    public IReadOnlyList<string> FindSoundAliases()
    {
        return FindFiles(Path.Combine(sdk, "share", "raw", "sound", "aliases"), "*.csv");
    }

    /// <summary>
    /// Finds GDT assets and effects whose names contain every word.
    /// </summary>
    /// <param name="text">The words to search for, separated by spaces.</param>
    /// <returns>The matching assets, with the types people export most first.</returns>
    public IReadOnlyList<Asset> Search(string text)
    {
        using var database = new GdtDatabase(Path.Combine(sdk, "gdtdb", "gdt.db"));
        var words   = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var assets  = database.Search(words).Where(asset => !catalogue.IsShipped(asset.Type, asset.Name)).Select(GetLinkerAsset).ToList();
        var effects = FindFiles(Path.Combine(sdk, "share", "raw", "fx"), "*.efx").Where(path => words.All(word => path.Contains(word, StringComparison.OrdinalIgnoreCase)));
        assets.AddRange(effects.Select(path => new Asset("fx", path)));
        return assets.Distinct().OrderBy(GetTypeOrder).ThenBy(asset => asset.Type).ThenBy(asset => asset.Name).ToList();
    }

    private static Asset GetLinkerAsset(Asset asset)
    {
        if (GdtDatabase.WeaponTypes.Contains(asset.Type))
        {
            return new Asset("weapon", asset.Name);
        }

        return asset.Type == "weaponcamotable" ? new Asset("weaponcamo", asset.Name) : asset;
    }

    private static int GetTypeOrder(Asset asset)
    {
        int index = Array.IndexOf(MainTypes, asset.Type);
        return index < 0 ? MainTypes.Length : index;
    }

    private IReadOnlyList<string> FindFiles(string directory, string pattern)
    {
        if (!Directory.Exists(directory))
        {
            return [];
        }

        var custom = Directory.EnumerateFiles(directory, pattern, SearchOption.AllDirectories).Where(path => catalogue.Classify(path) != StockStatus.Stock);
        return custom.Select(path => Path.GetRelativePath(directory, path)).Order(StringComparer.OrdinalIgnoreCase).ToList();
    }
}
