namespace Harvester.Desktop.ViewModels;

/// <summary>
/// A heading or line in a list of report sections.
/// </summary>
/// <param name="Name">The name of the row.</param>
/// <param name="Type">The type of the row, or how many lines a heading has.</param>
/// <param name="Detail">The text under the name, or an empty string.</param>
/// <param name="IsHeading">Whether the row starts a section.</param>
/// <param name="IsError">Whether the row starts a section of errors.</param>
public sealed record ReportRow(string Name, string Type, string Detail, bool IsHeading, bool IsError)
{
    /// <summary>
    /// Gets the folder and last part of the name.
    /// </summary>
    public DisplayName Display { get; } = new(Name);

    /// <summary>
    /// Puts the lines of every section under its heading.
    /// </summary>
    /// <param name="sections">The sections to show.</param>
    /// <returns>The rows in order.</returns>
    public static IReadOnlyList<ReportRow> Create(IEnumerable<ReportSection> sections)
    {
        var rows = new List<ReportRow>();
        foreach (var section in sections.Where(section => section.Lines.Count > 0))
        {
            rows.Add(new ReportRow(section.Title, $"{section.Lines.Count:N0}", string.Empty, true, section.IsError));
            rows.AddRange(section.Lines.Select(line => new ReportRow(line.Name, GetType(line), line.Detail, false, false)));
        }

        return rows;
    }

    private static string GetType(ReportLine line)
    {
        return line.Type.Length > 0 ? line.Type : Path.GetExtension(line.Name).TrimStart('.');
    }
}
