namespace Harvester.Files;

internal sealed class AnimationMappingAsset(SourcePaths paths) : AiFileAsset(paths, "animtables")
{
    public override bool Read(SourceFile file, List<FileReference> references, Queue<SourceFile> linked)
    {
        string path = file.Path;
        string text = SourceText.Read(path);
        if (text.Contains('"') || text.Contains(';'))
        {
            throw new InvalidDataException($"Invalid animation mapping table '{path}'.");
        }

        using var rows = new StringReader(text);
        int line = 0;
        while (rows.ReadLine() is { } row)
        {
            line++;
            string[] columns = row.Split(',');
            if (columns[0].Length <= 2 || columns[0][0] == '#')
            {
                continue;
            }

            foreach (string animation in columns.Skip(1))
            {
                if (animation.Length > 2 && animation[0] != '#' && !string.IsNullOrWhiteSpace(animation))
                {
                    references.Add(new FileReference(path, $"line {line} ({columns[0]})", new Asset("xanim", animation), true));
                }
            }
        }

        return true;
    }
}
