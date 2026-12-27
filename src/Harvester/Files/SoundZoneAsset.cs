using System.Text.Json;

namespace Harvester.Files;

internal sealed class SoundZoneAsset(SourcePaths paths) : FileAsset
{
    private static readonly Dictionary<string, string> Folders = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ALIAS"]   = "aliases",
        ["AMBIENT"] = "ambients"
    };

    public override string? FindPath(Asset asset)
    {
        return paths.FindRaw(Path.Combine("sound", "zoneconfig", SoundLanguage.ZoneName(asset.Name) + ".szc"));
    }

    public override bool Read(SourceFile file, List<FileReference> references, Queue<SourceFile> linked)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(File.ReadAllText(file.Path), new JsonDocumentOptions { AllowTrailingCommas = true });
        }
        catch (JsonException error)
        {
            throw new InvalidDataException($"Invalid sound zone config '{file.Path}'. {error.Message}", error);
        }

        using (document)
        {
            ReadSources(file, document.RootElement, references, linked);
        }

        return true;
    }

    private void ReadSources(SourceFile file, JsonElement root, List<FileReference> references, Queue<SourceFile> linked)
    {
        if (!root.TryGetProperty("Sources", out JsonElement sourceList) || sourceList.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidDataException($"Missing sound sources in '{file.Path}'.");
        }

        foreach (JsonElement source in sourceList.EnumerateArray())
        {
            if (!source.TryGetProperty("Type", out JsonElement type) || type.ValueKind != JsonValueKind.String)
            {
                continue;
            }

            if (!source.TryGetProperty("Filename", out JsonElement sourceFile) || sourceFile.ValueKind != JsonValueKind.String)
            {
                throw new InvalidDataException($"Missing sound source filename in '{file.Path}'.");
            }

            string filename = sourceFile.GetString()!;
            if (!Folders.TryGetValue(type.GetString()!, out string? folder))
            {
                continue;
            }

            string path = paths.FindSoundTable(folder, filename);
            linked.Enqueue(new SourceFile(file.Owner, path, false));
            if (File.Exists(path))
            {
                references.AddRange(SoundTable.Read(path).SelectMany(row => row.GetReferences()));
            }
        }

        foreach (SourceFile bank in FindBanks(file.Owner))
        {
            linked.Enqueue(bank);
        }
    }

    private IEnumerable<SourceFile> FindBanks(Asset asset)
    {
        string prefix = SoundLanguage.ZoneName(asset.Name) + "." + SoundLanguage.BankCode(asset.Name, paths.Language) + ".";
        string root = Path.Combine(paths.Project, "zone", "snd");
        if (Directory.Exists(root))
        {
            foreach (string path in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
            {
                string extension = Path.GetExtension(path);
                if ((extension.Equals(".sabl", StringComparison.OrdinalIgnoreCase) || extension.Equals(".sabs", StringComparison.OrdinalIgnoreCase)) && Path.GetFileName(path).StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    yield return new SourceFile(asset, path, false);
                }
            }
        }
    }
}
