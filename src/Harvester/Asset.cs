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
        Name = NormalizeName(Type, name, stripFxDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(Type);
        if (Name.Length == 0)
        {
            throw new ArgumentException($"'{name}' is not a valid {Type} name.");
        }
    }

    internal static bool HasName(string type, string name)
    {
        return NormalizeName(type, name, true).Length > 0;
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

    private static string NormalizeName(string type, string name, bool stripFxDirectory)
    {
        int start = name.LastIndexOfAny([':', ']']) + 1;
        string path = name[start..].Trim().ToLowerInvariant().Replace('\\', '/');
        while (path.Contains("//", StringComparison.Ordinal))
        {
            path = path.Replace("//", "/");
        }

        if (type == "fx")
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

        return path;
    }
}
