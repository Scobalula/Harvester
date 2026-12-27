namespace Harvester.Gdt;

internal sealed class MaterialTechnique
{
    public HashSet<string> Files { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> MissingShaders { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, MaterialImage> Images { get; } = new(StringComparer.OrdinalIgnoreCase);
    public bool IsComplete { get; set; }

    public bool UsesImage(string field)
    {
        return !IsComplete || Images.Count == 0 || Images.Values.Any(image => image.Field.Equals(field, StringComparison.OrdinalIgnoreCase));
    }
}
