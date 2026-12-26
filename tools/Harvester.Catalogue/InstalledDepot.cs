using SteamKit2;

namespace Harvester.Catalogue;

internal sealed record InstalledDepot(uint Id, ulong Manifest)
{
    public const uint AppId = 455130;

    public static string ManifestPath(string sdk)
    {
        return Path.GetFullPath(Path.Combine(sdk, "..", "..", $"appmanifest_{AppId}.acf"));
    }

    public static InstalledDepot[] Read(string sdk)
    {
        string path = ManifestPath(sdk);
        var app = KeyValue.LoadAsText(path) ?? throw new InvalidDataException($"Cannot read {path}.");
        if (app["appid"].AsUnsignedInteger() != AppId || !Path.GetFileName(Path.TrimEndingDirectorySeparator(sdk)).Equals(app["installdir"].Value, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"SDK directory does not match {path}.");
        }

        var depots = app["InstalledDepots"].Children.Select(item => new InstalledDepot(uint.Parse(item.Name!), item["manifest"].AsUnsignedLong())).OrderBy(item => item.Id).ToArray();
        if (!depots.Any(item => item.Id == 455131) || !depots.Any(item => item.Id == 499270) || depots.Any(item => item.Manifest == 0))
        {
            throw new InvalidDataException($"Both base and optional Mod Tools manifests are required in {path}.");
        }

        return depots;
    }
}
