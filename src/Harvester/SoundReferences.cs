using System.Text.Json;
using Microsoft.VisualBasic.FileIO;

namespace Harvester;

internal sealed class SoundReferences(AssetSources sources)
{
    private static readonly string[] AudioFields = ["FileSpec", "FileSpecSustain", "FileSpecRelease"];
    private static readonly HashSet<string> Languages = ["all", "en", "fr", "fc", "ge", "it", "es", "br", "ru", "ko", "fj", "bp", "ms", "ea", "he"];

    public static string ZoneName(string name)
    {
        int separator = name.LastIndexOf('.');
        return separator > 0 && Languages.Contains(name[(separator + 1)..]) ? name[..separator] : name;
    }

    public static string BankLanguage(string name, string language)
    {
        int separator = name.LastIndexOf('.');
        return separator > 0 && Languages.Contains(name[(separator + 1)..]) ? name[(separator + 1)..] : LanguageCode(language);
    }

    public static string LanguageCode(string language)
    {
        return language.ToLowerInvariant() switch
        {
            "english" or "polish" or "japanese" or "czech" or "traditionalchinese" or "simplifiedchinese" or "englishgerman" or "englishjapanese" => "en",
            "french" => "fr",
            "frenchcan" => "fc",
            "german" or "austrian" => "ge",
            "italian" => "it",
            "spanish" => "es",
            "british" => "br",
            "russian" => "ru",
            "korean" => "ko",
            "fulljapanese" => "fj",
            "portuguese" => "bp",
            "mexicanspanish" => "ms",
            "arabic" or "englisharabic" => "ea",
            "hebrew" => "he",
            _ => language.ToLowerInvariant()
        };
    }

    public void Read(SourceFile file, List<FileReference> references, Queue<SourceFile> linked)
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
            string folder = type.GetString()!.ToUpperInvariant() switch
            {
                "ALIAS" => "aliases",
                "AMBIENT" => "ambients",
                _ => ""
            };
            if (folder.Length == 0)
            {
                continue;
            }

            string path = sources.FindSoundTable(folder, filename);
            linked.Enqueue(new SourceFile(file.Owner, path, false));
            if (folder == "aliases" && File.Exists(path))
            {
                ReadAliases(file.Owner, path, references);
            }
        }

        foreach (SourceFile bank in sources.ReadSoundBanks(file.Owner))
        {
            linked.Enqueue(bank);
        }
    }

    private static void ReadAliases(Asset owner, string path, List<FileReference> references)
    {
        using var parser = new TextFieldParser(path);
        parser.SetDelimiters(",");
        parser.HasFieldsEnclosedInQuotes = true;
        parser.TrimWhiteSpace = false;
        string[] header = parser.ReadFields() ?? throw new InvalidDataException($"Missing sound alias header in '{path}'.");
        var columns = AudioFields.Select(field => Array.FindIndex(header, value => value.Equals(field, StringComparison.OrdinalIgnoreCase))).ToArray();
        int line = 1;
        while (!parser.EndOfData)
        {
            string[] row = parser.ReadFields() ?? [];
            line++;
            foreach (int column in columns)
            {
                if (column < 0 || column >= row.Length || string.IsNullOrWhiteSpace(row[column]))
                {
                    continue;
                }

                references.Add(new FileReference(path, $"line {line} ({header[column]})", new Asset("soundfile", row[column].Trim()), false) { Owner = owner });
            }
        }
    }
}
