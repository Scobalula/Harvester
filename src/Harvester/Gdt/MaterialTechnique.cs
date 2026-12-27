namespace Harvester.Gdt;

internal sealed class MaterialTechnique
{
    public HashSet<string> Files { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> ImageFields { get; } = new(StringComparer.OrdinalIgnoreCase);
    public bool IsComplete { get; set; }

    public bool UsesImage(string field)
    {
        return !IsComplete || ImageFields.Count == 0 || ImageFields.Contains(field);
    }
}
