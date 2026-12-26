namespace Harvester;

/// <summary>
/// A linker asset identified by type and canonical name.
/// </summary>
public sealed record Asset
{
    /// <summary>
    /// The linker type or GDF name.
    /// </summary>
    public string Type { get; }

    /// <summary>
    /// The normalized asset name.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Normalizes an asset request for lookups and asset list comparisons.
    /// </summary>
    /// <param name="type">The asset type.</param>
    /// <param name="name">The requested name.</param>
    public Asset(string type, string name) : this(type, name, true)
    {
    }

    private Asset(string type, string name, bool stripFxDirectory)
    {
        Type = type.Trim().ToLowerInvariant();
        int start = name.LastIndexOfAny([':', ']']) + 1;
        string path = name[start..].Trim().ToLowerInvariant().Replace('\\', '/');
        while (path.Contains("//", StringComparison.Ordinal))
        {
            path = path.Replace("//", "/");
        }

        if (Type == "fx")
        {
            if (stripFxDirectory && path.StartsWith("fx/", StringComparison.Ordinal))
            {
                path = path[3..];
            }

            if (path.EndsWith(".efx", StringComparison.Ordinal))
            {
                path = path[..^4];
            }
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(Type);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        Name = path;
    }

    internal static Asset FromEffectName(string name)
    {
        return new Asset("fx", name, false);
    }

    /// <summary>
    /// Formats the asset as a linker entry.
    /// </summary>
    /// <returns>The type and name separated by a comma.</returns>
    public override string ToString()
    {
        return $"{Type},{Name}";
    }
}
