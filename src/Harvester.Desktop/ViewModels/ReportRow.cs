namespace Harvester.Desktop.ViewModels;

/// <summary>
/// A heading or line in a list of report sections.
/// </summary>
/// <param name="Text">The text of the row.</param>
/// <param name="Detail">The secondary text of the row.</param>
/// <param name="IsHeading">Whether the row starts a section.</param>
/// <param name="IsError">Whether the row starts a section of errors.</param>
public sealed record ReportRow(string Text, string Detail, bool IsHeading, bool IsError)
{
    /// <summary>
    /// Gets whether the detail goes under the text.
    /// </summary>
    public bool HasDetailLine => !IsHeading && Detail.Length > 0;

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
            rows.Add(new ReportRow(section.Title, $"{section.Lines.Count:N0}", true, section.IsError));
            rows.AddRange(section.Lines.Select(line => new ReportRow(line.Text, line.Detail, false, false)));
        }

        return rows;
    }
}
