namespace Harvester;

/// <summary>
/// One line of a report.
/// </summary>
/// <param name="Text">The asset or file the line is about.</param>
/// <param name="Detail">What is known about it, or an empty string.</param>
public sealed record ReportLine(string Text, string Detail);
