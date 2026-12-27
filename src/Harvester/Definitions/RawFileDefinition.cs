using Harvester.Gdt;

namespace Harvester.Definitions;

internal class RawFileDefinition(FieldTargets targets, SourcePaths paths, string folder, params string[] fields) : Definition(targets)
{
    public override DefinitionContents Read(Asset owner, GdtEntry entry)
    {
        var contents = base.Read(owner, entry);
        foreach (string field in fields)
        {
            if (entry.Text(field) is { Length: > 0 } file)
            {
                contents.Files.Add(new SourceFile(owner, paths.FindRaw(Path.Combine(folder, file)), false));
            }
        }

        return contents;
    }
}
