using Harvester.Gdt;

namespace Harvester.Definitions;

internal sealed class DefinitionContents
{
    public List<SourceFile> Files { get; } = [];
    public List<SourceFile> MissingFiles { get; } = [];
    public List<MissingShader> MissingShaders { get; } = [];
    public List<FileReference> FileReferences { get; } = [];
    public List<AssetReference> References { get; } = [];
    public string? Package { get; set; }
    public GdtEntry? Layout { get; set; }
    public bool IsMissing { get; set; }
}
