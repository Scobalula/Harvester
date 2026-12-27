namespace Harvester;

/// <summary>
/// One line of a report.
/// </summary>
/// <param name="Type">The asset type, or an empty string if the line is not about an asset.</param>
/// <param name="Name">The asset name, file path or text the line is about.</param>
/// <param name="Detail">What is known about it, or an empty string.</param>
public sealed record ReportLine(string Type, string Name, string Detail)
{
    /// <summary>
    /// Gets the line as text, with assets as type,name.
    /// </summary>
    public string Text => Type.Length > 0 ? $"{Type},{Name}" : Name;
}
