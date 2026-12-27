namespace Harvester;

/// <summary>
/// A zone line that could not be used.
/// </summary>
/// <param name="Text">The line without comments.</param>
/// <param name="Source">The path of the file that contains the line, or null if it was requested directly.</param>
/// <param name="Reason">Why the line was skipped.</param>
public sealed record SkippedLine(string Text, string? Source, string Reason);
