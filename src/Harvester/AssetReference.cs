namespace Harvester;

/// <summary>
/// A dependency declared by a GDT field.
/// </summary>
/// <param name="EntryId">The referring entity ID.</param>
/// <param name="Field">The name of the field.</param>
/// <param name="Target">The referenced asset.</param>
public sealed record AssetReference(long EntryId, string Field, Asset Target)
{
    /// <summary>
    /// Whether the linker allows the target to be missing.
    /// </summary>
    public bool IsOptional { get; init; }

    /// <summary>
    /// Whether the target supplies source files without being loaded as an asset.
    /// </summary>
    public bool IsSourceOnly { get; init; }
}
