using Harvester.Gdt;

namespace Harvester;

internal sealed class CameraReferences(string sdk)
{
    private static readonly string[] NoteGroups = ["customnote", "startupnote", "shutdownnote"];

    public IReadOnlyList<AssetReference> Read(Asset owner, GdtEntry entry, List<SourceFile> files)
    {
        string filename = entry.Text("filename").Replace('\\', '/').TrimStart('/');
        if (filename.Length == 0)
        {
            return [];
        }

        string path = Path.GetFullPath(filename, Path.Combine(sdk, "xanim_export"));
        files.Add(new SourceFile(owner, path, false));

        var references = new List<AssetReference>();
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
                        references.Add(new AssetReference(entry.Id, parameterField, Asset.FromEffectName(effect)) { IsOptional = true });
                    }
                }
            }
        }

        return references;
    }
}
