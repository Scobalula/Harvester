using Harvester.Gdt;

namespace Harvester.Files;

internal sealed class ScriptAsset(SourcePaths paths) : RawFileAsset(paths, string.Empty, string.Empty)
{
    private static readonly HashSet<string> CompiledExtensions = [".gscc", ".cscc", ".gshc"];
    private readonly SourcePaths _paths = paths;

    public override bool Read(SourceFile file, List<FileReference> references, Queue<SourceFile> linked)
    {
        if (CompiledExtensions.Contains(Path.GetExtension(file.Owner.Name)))
        {
            return true;
        }

        var tokens = new SourceTokens(SourceText.Read(file.Path), ";");
        while (tokens.MoveNext())
        {
            if (!tokens.Quoted && tokens.Value.Equals("#insert", StringComparison.OrdinalIgnoreCase) && tokens.MoveNext())
            {
                linked.Enqueue(new SourceFile(file.Owner, _paths.FindRaw(tokens.Value), true));
            }
        }

        return true;
    }
}
