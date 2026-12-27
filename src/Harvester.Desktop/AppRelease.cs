using System.Reflection;
using System.Text.Json;

namespace Harvester.Desktop;

/// <summary>
/// A release of Harvester on GitHub.
/// </summary>
/// <param name="Version">The version of the release.</param>
/// <param name="Url">The page of the release.</param>
public sealed record AppRelease(Version Version, string Url)
{
    private const string LatestUrl = "https://api.github.com/repos/Scobalula/Harvester/releases/latest";

    /// <summary>
    /// Finds the latest release if it is newer than this one.
    /// </summary>
    /// <returns>The release, or null if this one is the latest or GitHub cannot be reached.</returns>
    public static async Task<AppRelease?> FindNewer()
    {
        try
        {
            using var client = new HttpClient();
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Harvester");

            using var release = JsonDocument.Parse(await client.GetStringAsync(LatestUrl));
            var version       = Version.Parse(release.RootElement.GetProperty("tag_name").GetString()!.TrimStart('v'));
            string url        = release.RootElement.GetProperty("html_url").GetString()!;
            return version > Assembly.GetEntryAssembly()!.GetName().Version ? new AppRelease(version, url) : null;
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException)
        {
            return null;
        }
    }
}
