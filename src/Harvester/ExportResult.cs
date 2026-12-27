using Harvester.Gdt;

namespace Harvester;

/// <summary>
/// The outcome of exporting a pack.
/// </summary>
/// <param name="Definitions">Custom definitions written to the pack GDT.</param>
/// <param name="Files">Source paths copied to the pack.</param>
/// <param name="ModifiedFiles">Copied paths that replace shipped files.</param>
/// <param name="OmittedDefinitions">Definitions left out because they change or may match shipped entries.</param>
/// <param name="OmittedFiles">Files left out because they cannot be compared or are outside the SDK.</param>
public sealed record ExportResult(IReadOnlyList<GdtSource> Definitions, IReadOnlyList<string> Files, IReadOnlyList<string> ModifiedFiles, IReadOnlyList<GdtSource> OmittedDefinitions, IReadOnlyList<string> OmittedFiles);
