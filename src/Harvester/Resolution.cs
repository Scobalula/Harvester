using Harvester.Gdt;

namespace Harvester;

/// <summary>
/// The definitions, references and files discovered during a resolution.
/// </summary>
/// <param name="Definitions">Selected entries in source order within each GDT.</param>
/// <param name="References">Dependencies discovered in GDT fields.</param>
/// <param name="Files">Source files and their owners.</param>
/// <param name="Ignored">Assets excluded by the supplied directives.</param>
/// <param name="Missing">Required requests without a matching definition or file handler.</param>
/// <param name="MissingOptional">Missing dependencies that the linker allows their owners to omit.</param>
public sealed record Resolution(IReadOnlyList<GdtSource> Definitions, IReadOnlyList<AssetReference> References, IReadOnlyList<SourceFile> Files, IReadOnlySet<Asset> Ignored, IReadOnlySet<Asset> Missing, IReadOnlySet<Asset> MissingOptional)
{
    /// <summary>
    /// Dependencies discovered in source files.
    /// </summary>
    public IReadOnlyList<FileReference> FileReferences { get; init; } = [];

    /// <summary>
    /// Assets whose source files could not be read, with the reason.
    /// </summary>
    public IReadOnlyDictionary<Asset, string> Invalid { get; init; } = new Dictionary<Asset, string>();

    /// <summary>
    /// Custom shaders without source, which the SDK does not ship compiled.
    /// </summary>
    public IReadOnlyList<MissingShader> MissingShaders { get; init; } = [];

    /// <summary>
    /// Zone lines that could not be used.
    /// </summary>
    public IReadOnlyList<SkippedLine> SkippedLines { get; init; } = [];
}
