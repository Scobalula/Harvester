using System.IO.Compression;
using System.Text.Json;
using Harvester.Gdt;

namespace Harvester.Definitions;

internal sealed class SiegeAnimationDefinition(FieldTargets targets, SourcePaths paths, GdtDatabase database) : Definition(targets)
{
    public override bool ReadsParents => false;

    public override DefinitionContents Read(Asset owner, GdtEntry entry)
    {
        var contents = new DefinitionContents();
        if (entry.Text("animationFile") is { Length: > 0 } filename)
        {
            string path = paths.FindAnimationExport(filename);
            if (File.Exists(path))
            {
                CheckIndex(path);
            }

            AddFile(owner, path, contents);
        }

        string name = entry.Text("boneLayout");
        if (!string.IsNullOrWhiteSpace(name))
        {
            var target = new Asset("xmodel", name);
            contents.References.Add(new AssetReference(entry.Id, "boneLayout", target) { IsSourceOnly = true });
            contents.Layout = database.FindEntry(target.Type, target.Name);
            if (contents.Layout?.Text("filename") is { Length: > 0 } model)
            {
                AddFile(owner, paths.FindModelExport(model), contents);
            }
        }

        contents.IsMissing = string.IsNullOrWhiteSpace(contents.Layout?.Text("filename")) || string.IsNullOrWhiteSpace(entry.Text("animationFile"));
        return contents;
    }

    private static void AddFile(Asset owner, string path, DefinitionContents contents)
    {
        var files = File.Exists(path) ? contents.Files : contents.MissingFiles;
        files.Add(new SourceFile(owner, path, false));
    }

    private static void CheckIndex(string path)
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
