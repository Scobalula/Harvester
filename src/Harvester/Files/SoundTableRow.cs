namespace Harvester.Files;

internal sealed class SoundTableRow(string path, int line, string[] header, string[] values)
{
    private static readonly Dictionary<string, string> ReferenceTypes = new()
    {
        ["FileSpec"]        = "soundfile",
        ["FileSpecSustain"] = "soundfile",
        ["FileSpecRelease"] = "soundfile",
        ["Template"]        = "soundtemplate",
        ["Duck"]            = "soundduck"
    };

    public string Name => Find("Name");

    public IEnumerable<FileReference> GetReferences()
    {
        foreach (var (column, type) in ReferenceTypes)
        {
            string name = Find(column);
            if (name.Length > 0)
            {
                yield return new FileReference(path, $"line {line} ({column})", new Asset(type, name), false);
            }
        }
    }

    private string Find(string column)
    {
        int index = Array.FindIndex(header, name => name.Equals(column, StringComparison.OrdinalIgnoreCase));
        return index < 0 || index >= values.Length ? string.Empty : values[index].Trim();
    }
}
