using Harvester.Definitions;
using Harvester.Files;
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
        var lists       = new AssetList(_sdk, _project, _language);
        var paths       = new SourcePaths(_sdk, _project, _language);
        var files       = new FileAssets(paths, database);
        var definitions = new DefinitionTypes(paths, database, lists.BundleTypes);
        return new AssetWalker(lists, database, files, definitions).Walk(lines);
    }
}
