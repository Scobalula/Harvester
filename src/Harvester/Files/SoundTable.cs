using Microsoft.VisualBasic.FileIO;

namespace Harvester.Files;

internal static class SoundTable
{
    public static IEnumerable<SoundTableRow> Read(string path)
    {
        using var parser = new TextFieldParser(path);
        parser.SetDelimiters(",");
        parser.HasFieldsEnclosedInQuotes = true;
        parser.TrimWhiteSpace = false;

        string[] header = parser.ReadFields() ?? throw new InvalidDataException($"Missing sound table header in '{path}'.");
        for (int line = 2; !parser.EndOfData; line++)
        {
            string[] values = parser.ReadFields() ?? [];
            if (values.Length > 0 && values[0].Length > 0 && values[0][0] != '#')
            {
                yield return new SoundTableRow(path, line, header, values);
            }
        }
    }
}
