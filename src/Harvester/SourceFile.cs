namespace Harvester;

/// <summary>
/// A source file referenced by an asset.
/// </summary>
/// <param name="Owner">The asset that requires the file.</param>
/// <param name="Path">The absolute source path.</param>
/// <param name="RequiresParsing">Whether the file may still contain unresolved references.</param>
public sealed record SourceFile(Asset Owner, string Path, bool RequiresParsing);
