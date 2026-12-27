using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Harvester;

/// <summary>
/// Describes a package. Stored as package.json in the pack folder.
/// </summary>
public sealed record PackageInfo
{
    private static readonly PackageInfoContext Context = new(new JsonSerializerOptions
    {
        AllowTrailingCommas    = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder                = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        PropertyNamingPolicy   = JsonNamingPolicy.CamelCase,
        ReadCommentHandling    = JsonCommentHandling.Skip,
        WriteIndented          = true
    });

    /// <summary>
    /// Gets the name of the package.
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// Gets the version of the package.
    /// </summary>
    public string? Version { get; init; }

    /// <summary>
    /// Gets who made the package.
    /// </summary>
    public string? Author { get; init; }

    /// <summary>
    /// Gets what the package contains.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Gets the website of the package or its author.
    /// </summary>
    public string? Website { get; init; }

    /// <summary>
    /// Reads package information.
    /// </summary>
    /// <param name="path">The path to a package.json.</param>
    /// <returns>The information in the file.</returns>
    public static PackageInfo Read(string path)
    {
        PackageInfo? info;
        try
        {
            info = JsonSerializer.Deserialize(File.ReadAllText(path), Context.PackageInfo);
        }
        catch (JsonException error)
        {
            throw new InvalidDataException($"Cannot read '{path}'. {error.Message}", error);
        }

        if (string.IsNullOrWhiteSpace(info?.Name))
        {
            throw new InvalidDataException($"'{path}' needs a name.");
        }

        return info;
    }

    /// <summary>
    /// Writes package information.
    /// </summary>
    /// <param name="path">The path to a package.json.</param>
    public void Write(string path)
    {
        File.WriteAllText(path, JsonSerializer.Serialize(this, Context.PackageInfo));
    }
}
