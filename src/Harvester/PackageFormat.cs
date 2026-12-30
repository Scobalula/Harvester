namespace Harvester;

/// <summary>
/// The archive format used to package an exported pack.
/// </summary>
public enum PackageFormat
{
    /// <summary>
    /// Creates a solid 7z archive using LZMA2 compression.
    /// </summary>
    SevenZip,

    /// <summary>
    /// Creates a ZIP archive using Deflate compression.
    /// </summary>
    Zip
}
