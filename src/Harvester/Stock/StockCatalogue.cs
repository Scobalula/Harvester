using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Harvester.Gdt;

namespace Harvester.Stock;

/// <summary>
/// Compares resolved sources with the embedded Mod Tools snapshot.
/// </summary>
public sealed class StockCatalogue
{
    private static readonly Lazy<StockIndex> Embedded = new(LoadIndex);
    private readonly string _sdk;
    private readonly StockIndex _index;

    /// <summary>
    /// Uses the bundled base and optional Mod Tools depots.
    /// </summary>
    /// <param name="sdk">The SDK directory used to resolve relative paths.</param>
    public StockCatalogue(string sdk) : this(sdk, Embedded.Value)
    {
    }

    internal StockCatalogue(string sdk, StockIndex index)
    {
        _sdk   = Path.GetFullPath(sdk);
        _index = index;
    }

    /// <summary>
    /// Compares an individual definition independently of its containing file.
    /// </summary>
    /// <param name="source">The resolved GDT declaration.</param>
    /// <returns>The status of the declaration.</returns>
    public StockStatus Classify(GdtSource source)
    {
        string name = source.Entry.Name;
        if (source.Fingerprint.Length == 0 || _index.Find(StockIndex.DefinitionKey(name, null)).HasValue)
        {
            return StockStatus.Unknown;
        }

        var expected = _index.Find(StockIndex.DefinitionKey(name, source.Entry.Gdf));
        if (!expected.HasValue)
        {
            return StockStatus.Custom;
        }

        return Compare(expected.Value, Convert.FromHexString(source.Fingerprint));
    }

    /// <summary>
    /// Compares a resolved file with the fingerprint at its SDK-relative path, ignoring line endings.
    /// </summary>
    /// <param name="path">The resolved source path.</param>
    /// <returns>The status of the file.</returns>
    public StockStatus Classify(string path)
    {
        string relative = Path.GetRelativePath(_sdk, path).Replace('\\', '/');
        if (relative.StartsWith("../", StringComparison.Ordinal) || Path.IsPathRooted(relative) || !File.Exists(path))
        {
            return StockStatus.Unknown;
        }

        var expected = _index.Find(StockIndex.FileKey(relative));
        if (!expected.HasValue)
        {
            return StockStatus.Custom;
        }

        using (var file = File.OpenRead(path))
        {
            var status = Compare(expected.Value, SHA1.HashData(file));
            if (status != StockStatus.Modified)
            {
                return status;
            }
        }

        return MatchesOtherLineEndings(expected.Value, path) ? StockStatus.Stock : StockStatus.Modified;
    }

    internal bool IsShipped(string gdf, string name)
    {
        return _index.Find(StockIndex.DefinitionKey(name, null)).HasValue || _index.Find(StockIndex.DefinitionKey(name, gdf)).HasValue;
    }

    private static bool MatchesOtherLineEndings(UInt128 expected, string path)
    {
        string unix = File.ReadAllText(path, Encoding.Latin1).Replace("\r\n", "\n");
        string windows = unix.Replace("\n", "\r\n");
        return new[] { unix, windows }.Any(text => Compare(expected, SHA1.HashData(Encoding.Latin1.GetBytes(text))) == StockStatus.Stock);
    }

    private static StockStatus Compare(UInt128 expected, ReadOnlySpan<byte> digest)
    {
        if (expected == 0)
        {
            return StockStatus.Unknown;
        }

        return expected == BinaryPrimitives.ReadUInt128LittleEndian(digest) ? StockStatus.Stock : StockStatus.Modified;
    }

    private static StockIndex LoadIndex()
    {
        using var stream = typeof(StockCatalogue).Assembly.GetManifestResourceStream(typeof(StockCatalogue), "ModTools.bin")!;
        return new StockIndex(stream);
    }
}
