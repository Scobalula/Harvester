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
            var technique = _techniques.Find(materialType);
            foreach (var (texture, image) in technique.Images)
            {
                if (image.Default.Length > 0 && entry.Text(image.Field).Length == 0)
                {
                    contents.References.Add(new AssetReference(entry.Id, texture, new Asset("image", image.Default)));
                }
            }

            var techset = new Asset("techset", materialType);
            if (_techsets.Add(techset))
            {
                contents.Files.AddRange(technique.Files.Select(path => new SourceFile(techset, path, false)));
                contents.MissingFiles.AddRange(technique.MissingShaders.Select(shader => new SourceFile(new Asset("shader", shader), shader, false)));
            }
        }

        return contents;
    }

    protected override bool IsUsed(GdtEntry entry, GdtField field, string target)
    {
        return target != "image" || _techniques.Find(entry.Text("materialType")).UsesImage(field.Key);
    }
}
