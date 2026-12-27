using Harvester.Gdt;

namespace Harvester.Definitions;

internal sealed class CameraDefinition(FieldTargets targets, SourcePaths paths) : Definition(targets)
{
    private static readonly string[] NoteGroups = ["customnote", "startupnote", "shutdownnote"];

    public override bool ReadsParents => false;

    public override DefinitionContents Read(Asset owner, GdtEntry entry)
    {
        var contents = new DefinitionContents();
        string filename = entry.Text("filename").Replace('\\', '/').TrimStart('/');
        if (string.IsNullOrWhiteSpace(filename))
        {
            contents.IsMissing = true;
            return contents;
        }

        contents.Files.Add(new SourceFile(owner, paths.FindAnimationExport(filename), false));
        foreach (string group in NoteGroups)
        {
            int count = group == "customnote" ? 50 : 10;
            int emptySlots = 0;
            for (int i = 0; i < count; i++)
            {
                string prefix = $"{group}{i}";
                string parameterField = prefix + "actionparam1";
                string parameter = entry.Text(parameterField);
                if (parameter.Length == 0)
                {
                    if (++emptySlots == 3)
                    {
                        break;
                    }

                    continue;
                }

                if (parameter.Equals("None", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                emptySlots = 0;
                if (entry.Text(prefix + "action").Contains("fx", StringComparison.OrdinalIgnoreCase))
                {
                    string effect = parameter[..Math.Min(parameter.Length, 511)];
                    if (effect.Contains(".efx", StringComparison.OrdinalIgnoreCase))
                    {
                        effect = effect[..^4];
                    }

                    if (!string.IsNullOrWhiteSpace(effect))
                    {
                        contents.References.Add(new AssetReference(entry.Id, parameterField, Asset.FromEffectName(effect)) { IsOptional = true });
                    }
                }
            }
        }

        return contents;
    }
}
