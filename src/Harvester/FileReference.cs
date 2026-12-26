namespace Harvester;

/// <summary>
/// An asset dependency declared in a source file.
/// </summary>
/// <param name="Source">The path of the referring file.</param>
/// <param name="Field">The field or row that declares the dependency.</param>
/// <param name="Target">The referenced asset.</param>
/// <param name="IsOptional">Whether the linker allows the target to be missing.</param>
public sealed record FileReference(string Source, string Field, Asset Target, bool IsOptional)
{
    /// <summary>
    /// The asset whose source file declares the reference.
    /// </summary>
    public Asset? Owner { get; init; }
}
