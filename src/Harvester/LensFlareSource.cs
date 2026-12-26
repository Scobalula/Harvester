namespace Harvester;

internal sealed record LensFlareSource(string Path, string Name, string Id, uint Checksum, string Grime, IReadOnlyList<string> Textures);
