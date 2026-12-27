namespace Harvester;

/// <summary>
/// Report lines about the same issue.
/// </summary>
/// <param name="Title">The issue.</param>
/// <param name="IsError">Whether the pack is incomplete because of the issue.</param>
/// <param name="Lines">The assets and files that have the issue.</param>
public sealed record ReportSection(string Title, bool IsError, IReadOnlyList<ReportLine> Lines);
