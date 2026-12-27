using Harvester.Gdt;

namespace Harvester.Definitions;

internal sealed class MaterialDefinition(FieldTargets targets, SourcePaths paths) : Definition(targets)
{
    private readonly MaterialTechniques _techniques = new(paths.Sdk, paths.Project);
    private readonly HashSet<Asset> _techsets       = [];

    public override DefinitionContents Read(Asset owner, GdtEntry entry)
    {
        var contents = base.Read(owner, entry);
        if (entry.Text("materialType") is { Length: > 0 } materialType)
        {
            var techset = new Asset("techset", materialType);
            if (_techsets.Add(techset))
            {
                contents.Files.AddRange(_techniques.Find(materialType).Files.Select(path => new SourceFile(techset, path, false)));
            }
        }

        return contents;
    }

    protected override bool IsUsed(GdtEntry entry, GdtField field, string target)
    {
        return target != "image" || _techniques.Find(entry.Text("materialType")).UsesImage(field.Key);
    }
}
