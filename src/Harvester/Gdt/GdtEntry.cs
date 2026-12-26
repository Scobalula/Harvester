namespace Harvester.Gdt;

/// <summary>
/// An asset definition and its location in the original GDT file.
/// </summary>
/// <param name="Id">The entity ID in this database.</param>
/// <param name="Name">The stored asset name.</param>
/// <param name="Gdf">The asset definition type.</param>
/// <param name="SourcePath">The GDT path recorded by the SDK.</param>
/// <param name="Sequence">The zero-based position in the file.</param>
/// <param name="EndLine">The one-based line containing the closing brace.</param>
/// <param name="ParentId">The inherited entity ID, if any.</param>
/// <param name="Fields">The effective field values, including inherited values.</param>
public sealed record GdtEntry(long Id, string Name, string Gdf, string SourcePath, int Sequence, int EndLine, long? ParentId, IReadOnlyDictionary<string, object?> Fields)
{
    internal int Number(string key)
    {
        return Convert.ToInt32(Fields.GetValueOrDefault(key));
    }

    internal string Text(string key)
    {
        return Fields.GetValueOrDefault(key) as string ?? string.Empty;
    }
}
