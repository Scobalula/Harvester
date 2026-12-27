namespace Harvester.Files;

internal sealed class BehaviorStateMachineAsset(SourcePaths paths) : AiFileAsset(paths, "behavior")
{
    public override bool Read(SourceFile file, List<FileReference> references, Queue<SourceFile> linked)
    {
        return false;
    }
}
