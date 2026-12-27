namespace Harvester.Files;

internal sealed class AnimationSelectorAsset(SourcePaths paths) : AiFileAsset(paths, "animtables")
{
    public override bool Read(SourceFile file, List<FileReference> references, Queue<SourceFile> linked)
    {
        string path = FindAiFile("animtables/ast_definitions.json");
        if (File.Exists(path))
        {
            linked.Enqueue(new SourceFile(file.Owner, path, false));
        }

        return true;
    }
}
