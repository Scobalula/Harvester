using Harvester.Gdt;

namespace Harvester;

/// <summary>
/// The content of an exported pack.
/// </summary>
/// <param name="Directory">The full path of the pack folder.</param>
/// <param name="Definitions">Definitions in the pack that the assets use.</param>
/// <param name="Gdts">Source paths of GDTs copied to the pack.</param>
/// <param name="Files">Source paths of other files copied to the pack.</param>
/// <param name="ModifiedFiles">Copied paths that replace shipped files.</param>
/// <param name="OmittedDefinitions">Definitions left out because they change or may match entries of a shipped GDT.</param>
/// <param name="OmittedFiles">Files left out because they cannot be compared or are outside the SDK.</param>
public sealed record ExportResult(string Directory, IReadOnlyList<GdtSource> Definitions, IReadOnlyList<string> Gdts, IReadOnlyList<string> Files, IReadOnlyList<string> ModifiedFiles, IReadOnlyList<GdtSource> OmittedDefinitions, IReadOnlyList<string> OmittedFiles)
{
    /// <summary>
    /// Gets whether there is nothing to write.
    /// </summary>
    public bool IsEmpty => Definitions.Count == 0 && Files.Count == 0;

    /// <summary>
    /// Gets the definitions taken out of shipped GDTs, which cannot be copied whole.
    /// </summary>
    public IReadOnlyList<GdtSource> ExtractedDefinitions => Definitions.ExceptBy(Gdts, definition => definition.Entry.SourcePath, StringComparer.OrdinalIgnoreCase).ToList();

    internal IEnumerable<string> Sources => Definitions.Concat(OmittedDefinitions).Select(definition => definition.Entry.SourcePath).Concat(Files).Concat(OmittedFiles).Distinct(StringComparer.OrdinalIgnoreCase);
}
