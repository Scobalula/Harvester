using System.Text.RegularExpressions;

namespace Harvester.Gdt;

/// <summary>
/// The original line range of a GDT definition.
/// </summary>
/// <param name="Entry">The corresponding database entry.</param>
/// <param name="StartLine">The one-based line containing the declaration.</param>
/// <param name="ParentName">The parent named by a derived declaration.</param>
public sealed record GdtSource(GdtEntry Entry, int StartLine, string? ParentName)
{
    internal static IEnumerable<GdtSource> Read(string path, IEnumerable<GdtEntry> entries)
    {
        var selected = entries.ToDictionary(entry => entry.EndLine);
        int lineNumber = 0;
        int start      = 0;
        Match? header = null;

        foreach (string line in File.ReadLines(path))
        {
            lineNumber++;
            string text = line.TrimStart();
            if (header == null && text.StartsWith('"'))
            {
                var match = Regex.Match(text, """^"(?<name>[^"]+)"\s*(?:\(\s*"(?<gdf>[^"]+)"\s*\)|\[\s*"(?<parent>[^"]+)"\s*\])""");
                if (match.Success)
                {
                    start  = lineNumber;
                    header = match;
                }
            }

            if (!text.StartsWith('}'))
            {
                continue;
            }

            if (selected.Remove(lineNumber, out var entry))
            {
                if (header == null || header.Groups["name"].Value != entry.Name)
                {
                    throw new InvalidDataException($"Expected '{entry.Name}' ending at {path}:{lineNumber}. Refresh GDTDB.");
                }

                var parent = header.Groups["parent"];
                string type = header.Groups["gdf"].Value;
                if (parent.Success != entry.ParentId.HasValue || (!parent.Success && !type.Equals(entry.Gdf + ".gdf", StringComparison.OrdinalIgnoreCase)))
                {
                    throw new InvalidDataException($"Definition mismatch at {path}:{start}. Refresh GDTDB.");
                }

                yield return new GdtSource(entry, start, parent.Success ? parent.Value : null);
                if (selected.Count == 0)
                {
                    yield break;
                }
            }

            header = null;
        }

        throw new InvalidDataException($"Could not locate '{selected.Values.First().Name}' in {path}. Refresh GDTDB.");
    }
}
