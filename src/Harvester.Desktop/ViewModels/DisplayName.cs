namespace Harvester.Desktop.ViewModels;

/// <summary>
/// A name split at its last slash, so that the folder can be shown dimmed.
/// </summary>
public sealed class DisplayName
{
    /// <summary>
    /// Gets the part before the last slash, including it.
    /// </summary>
    public string Folder { get; }

    /// <summary>
    /// Gets the part after the last slash.
    /// </summary>
    public string Leaf { get; }

    /// <summary>
    /// Splits a name.
    /// </summary>
    /// <param name="name">The asset name or file path.</param>
    public DisplayName(string name)
    {
        int start = name.LastIndexOfAny(['\\', '/']) + 1;
        Folder = name[..start];
        Leaf   = name[start..];
    }
}
