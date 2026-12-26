namespace Harvester.Stock;

/// <summary>
/// How a source compares with the installed Mod Tools depots.
/// </summary>
public enum StockStatus
{
    /// <summary>
    /// No reliable comparison is available.
    /// </summary>
    Unknown,

    /// <summary>
    /// Matches a shipped source.
    /// </summary>
    Stock,

    /// <summary>
    /// Changes a shipped source.
    /// </summary>
    Modified,

    /// <summary>
    /// Absent from the indexed depots.
    /// </summary>
    Custom
}
