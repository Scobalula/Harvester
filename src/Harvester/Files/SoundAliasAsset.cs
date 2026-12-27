using Microsoft.VisualBasic.FileIO;

namespace Harvester.Files;

internal sealed class SoundAliasAsset(SourcePaths paths) : FileAsset
{
    private static readonly string[] AudioFields = ["FileSpec", "FileSpecSustain", "FileSpecRelease"];

    public override string? FindPath(Asset asset)
    {
        return paths.FindSoundTable("aliases", asset.Name);
    }

    public override bool Read(SourceFile file, List<FileReference> references, Queue<SourceFile> linked)
    {
        ReadAliases(file.Owner, file.Path, references);
        return true;
    }

    public static void ReadAliases(Asset owner, string path, List<FileReference> references)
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
