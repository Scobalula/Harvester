using System.Security.Cryptography;
using Harvester.Gdt;
using Microsoft.Data.Sqlite;

namespace Harvester.Stock;

/// <summary>
/// Compares resolved sources with the installed Mod Tools manifests offline.
/// </summary>
public sealed class StockCatalogue : IDisposable
{
    private readonly string _sdk;
    private readonly SqliteConnection _connection;

    private StockCatalogue(string sdk, SqliteConnection connection)
    {
        _sdk        = sdk;
        _connection = connection;
    }

    /// <summary>
    /// Opens the local catalogue only when the installed manifests match.
    /// </summary>
    /// <param name="sdk">The Steam Mod Tools directory.</param>
    /// <returns>The matching catalogue or null when absent or outdated.</returns>
    public static StockCatalogue? Open(string sdk)
    {
        sdk = Path.GetFullPath(sdk);
        string path = CataloguePath(sdk);
        if (!File.Exists(path))
        {
            return null;
        }

        var connection = SqliteRuntime.Connect(path, SqliteOpenMode.ReadOnly);
        try
        {
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT path, hash FROM installation";
            using var reader = command.ExecuteReader();
            if (reader.Read() && File.Exists(reader.GetString(0)))
            {
                using var file = File.OpenRead(reader.GetString(0));
                if (SHA256.HashData(file).AsSpan().SequenceEqual((byte[])reader[1]))
                {
                    return new StockCatalogue(sdk, connection);
                }
            }
        }
        catch (Exception error) when (error is SqliteException or IOException or UnauthorizedAccessException)
        {
            connection.Dispose();
            throw;
        }

        connection.Dispose();
        return null;
    }

    /// <summary>
    /// Compares an individual definition independently of its containing file.
    /// </summary>
    /// <param name="source">The resolved GDT declaration.</param>
    /// <returns>The status of the declaration.</returns>
    public StockStatus Classify(GdtSource source)
    {
        if (source.Fingerprint.Length == 0)
        {
            return StockStatus.Unknown;
        }

        using var command = _connection.CreateCommand();
        command.CommandText = "SELECT DISTINCT gdf, fingerprint FROM definitions WHERE name = $name AND (gdf = $gdf OR gdf IS NULL)";
        command.Parameters.AddWithValue("$name", source.Entry.Name);
        command.Parameters.AddWithValue("$gdf", source.Entry.Gdf);
        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return StockStatus.Custom;
        }

        if (reader.IsDBNull(0))
        {
            return StockStatus.Unknown;
        }

        bool matches = reader.GetString(1) == source.Fingerprint;
        if (reader.Read())
        {
            return StockStatus.Unknown;
        }

        return matches ? StockStatus.Stock : StockStatus.Modified;
    }

    /// <summary>
    /// Compares an SDK file with its Steam size and hash.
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

        using var command = _connection.CreateCommand();
        command.CommandText = "SELECT size, hash FROM files WHERE path = $path";
        command.Parameters.AddWithValue("$path", relative);
        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return StockStatus.Custom;
        }

        using var file = File.OpenRead(path);
        bool matches = file.Length == reader.GetInt64(0) && SHA1.HashData(file).AsSpan().SequenceEqual((byte[])reader[1]);
        return matches ? StockStatus.Stock : StockStatus.Modified;
    }

    /// <summary>
    /// Closes the local catalogue.
    /// </summary>
    public void Dispose()
    {
        _connection.Dispose();
    }

    internal static string CataloguePath(string sdk)
    {
        string identity = Path.TrimEndingDirectorySeparator(sdk).ToUpperInvariant();
        string key = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(identity)));
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Harvester", key + ".db");
    }
}
