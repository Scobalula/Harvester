using Harvester.Gdt;

namespace Harvester.Definitions;

internal sealed class ImageDefinition(FieldTargets targets, SourcePaths paths) : PictureDefinition(targets, paths, "mipMask")
{
    private static readonly string[] BaseFields      = ["baseImage"];
    private static readonly string[] CompositeFields = ["compositeImage1", "compositeImage2", "compositeImage3", "compositeImage4"];
    private static readonly string[] CubeFaces       = ["rt", "lf", "bk", "ft", "up", "dn"];

    public override DefinitionContents Read(Asset owner, GdtEntry entry)
    {
        var contents = base.Read(owner, entry);
        foreach (string field in entry.Text("type") == "composite" ? CompositeFields : BaseFields)
        {
            string path = entry.Text(field).Split(',')[0];
            if (path.Length == 0)
            {
                continue;
            }

            string extension = Path.GetExtension(path);
            string stem = path[..^extension.Length];
            if (entry.Text("imageType") == "Cube" && !extension.Equals(".dds", StringComparison.OrdinalIgnoreCase) && stem.EndsWith("_ft", StringComparison.OrdinalIgnoreCase))
            {
                foreach (string face in CubeFaces)
                {
                    AddPicture(owner, stem[..^2] + face + extension, contents);
                }
            }
            else
            {
                AddPicture(owner, path, contents);
            }
        }

        return contents;
    }
}
