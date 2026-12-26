namespace Harvester.Gdt;

/// <summary>
/// The original line range of a GDT definition.
/// </summary>
/// <param name="Entry">The corresponding database entry.</param>
/// <param name="StartLine">The one-based line containing the declaration.</param>
/// <param name="ParentName">The parent named by a derived declaration.</param>
public sealed record GdtSource(GdtEntry Entry, int StartLine, string? ParentName)
{
    internal string Fingerprint { get; init; } = string.Empty;

    internal static IEnumerable<GdtSource> Read(string path, IEnumerable<GdtEntry> entries)
    {
        var selected = entries.ToDictionary(entry => entry.EndLine);
        foreach (var definition in GdtDefinition.Parse(File.ReadAllText(path), path))
        {
            if (!selected.Remove(definition.End, out var entry))
            {
                continue;
            }

            if (definition.Name != entry.Name || definition.Derived != entry.ParentId.HasValue || (!definition.Derived && !definition.Target.Equals(entry.Gdf + ".gdf", StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidDataException($"Definition mismatch at {path}:{definition.Start}. Refresh GDTDB.");
            }

            yield return new GdtSource(entry, definition.Start, definition.Derived ? definition.Target : null)
            {
                Fingerprint = definition.Fingerprint
            };

            if (selected.Count == 0)
            {
                yield break;
            }
        }

        throw new InvalidDataException($"Could not locate '{selected.Values.First().Name}' in {path}. Refresh GDTDB.");
    }
}
