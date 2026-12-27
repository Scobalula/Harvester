namespace Harvester;

/// <summary>
/// A shader whose source is not in the SDK or project.
/// </summary>
/// <param name="Name">The shader path declared by the techset.</param>
/// <param name="Techset">The techset that uses the shader.</param>
public sealed record MissingShader(string Name, string Techset);
