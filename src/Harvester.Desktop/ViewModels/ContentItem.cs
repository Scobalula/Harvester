namespace Harvester.Desktop.ViewModels;

/// <summary>
/// Something that can be added to a pack.
/// </summary>
/// <param name="line">The package or zone line to request.</param>
/// <param name="type">The type shown next to the name.</param>
/// <param name="name">The name to show.</param>
public sealed class ContentItem(string line, string type, string name) : ObservableObject
{
    /// <summary>
    /// Gets the package or zone line to request.
    /// </summary>
    public string Line { get; } = line;

    /// <summary>
    /// Gets the type shown next to the name.
    /// </summary>
    public string Type { get; } = type;

    /// <summary>
    /// Gets the name to show.
    /// </summary>
    public string Name { get; } = name;

    /// <summary>
    /// Gets the part of the name before the last slash.
    /// </summary>
    public string Folder { get; } = name[..(name.LastIndexOfAny(['\\', '/']) + 1)];

    /// <summary>
    /// Gets the part of the name after the last slash.
    /// </summary>
    public string Leaf { get; } = name[(name.LastIndexOfAny(['\\', '/']) + 1)..];

    /// <summary>
    /// Gets or sets whether the item is in the pack.
    /// </summary>
    public bool IsInPack
    {
        get;
        set => Set(ref field, value);
    }
}
