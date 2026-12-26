using System.IO.Compression;
using System.Text.Json;
using Harvester.Gdt;

namespace Harvester;

internal sealed class SiegeAnimationSources(string sdk, GdtDatabase database)
{
    public GdtEntry? Read(Asset owner, GdtEntry entry, List<SourceFile> files, List<SourceFile> missingFiles, List<AssetReference> references)
    {
        string filename = entry.Text("animationFile");
        if (filename.Length > 0)
        {
            string path = Path.GetFullPath(filename, Path.Combine(sdk, "xanim_export"));
            var file = new SourceFile(owner, path, false);
            if (File.Exists(path))
            {
                ReadIndex(path);
                files.Add(file);
            }
            else
            {
                missingFiles.Add(file);
            }
        }

        string name = entry.Text("boneLayout");
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var target = new Asset("xmodel", name);
        references.Add(new AssetReference(entry.Id, "boneLayout", target) { IsSourceOnly = true });
        var layout = database.FindEntry(target.Type, target.Name);
        if (layout?.Text("filename") is { Length: > 0 } model)
        {
            string path = Path.GetFullPath(model, Path.Combine(sdk, "model_export"));
            var file = new SourceFile(owner, path, false);
            (File.Exists(path) ? files : missingFiles).Add(file);
        }

        return layout;
    }

    private static void ReadIndex(string path)
    {
        using var archive = ZipFile.OpenRead(path);
        var index = archive.GetEntry("index.json") ?? throw new InvalidDataException($"Missing index.json in siege animation '{path}'.");
        using var stream = index.Open();
        try
        {
            using var document = JsonDocument.Parse(stream);
            if (document.RootElement.ValueKind != JsonValueKind.Object || !document.RootElement.TryGetProperty("animation", out var animation) || animation.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidDataException($"Missing animation metadata in '{path}'.");
            }
        }
        catch (JsonException error)
        {
            throw new InvalidDataException($"Invalid siege animation index in '{path}'. {error.Message}", error);
        }
    }
}
