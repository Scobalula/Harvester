using Microsoft.Data.Sqlite;

namespace Harvester.Gdt;

/// <summary>
/// Reads entries from the SDK's GDT database. Use one instance per worker.
/// </summary>
public sealed class GdtDatabase : IDisposable
{
    private static readonly string EntryQuery;
    private static readonly HashSet<string> MaterialPrefixes = ["mc", "wc", "ei", "el", "ec", "mcs", "vd", "vdd"];

    private static readonly Dictionary<string, string[]> AssetTypes = new()
    {
        ["customizationtable"]          = ["charactercustomizationtable"],
        ["customizationtable_feimages"] = ["charactercustomizationtable"],
        ["customizationtablecolor"]     = ["customizationcolor"],
        ["image"]                       = ["image", "light", "emblem"],
        ["lensflaredef"]                = ["lensflare"],
        ["maptableloadingimages"]       = ["maptable"],
        ["weapon"]                      = ["bulletweapon", "dualwieldprojectileweapon", "dualwieldweapon", "gasweapon", "grenadeweapon", "meleeweapon", "projectileweapon", "turretweapon", "cybercomweapon"],
        ["weaponcamo"]                  = ["weaponcamotable", "weaponcamo"]
    };

    private readonly SqliteConnection _connection;

    internal static IReadOnlyList<string> WeaponTypes => AssetTypes["weapon"];

    static GdtDatabase()
    {
        SQLitePCL.raw.SetProvider(new SQLitePCL.SQLite3Provider_e_sqlite3());

        using var stream = typeof(GdtDatabase).Assembly.GetManifestResourceStream(typeof(GdtDatabase), "Entry.sql")!;
        using var reader = new StreamReader(stream);
        EntryQuery = reader.ReadToEnd();
    }

    /// <summary>
    /// Opens an existing GDT database for reading.
    /// </summary>
    /// <param name="databasePath">The path to gdtdb\gdt.db.</param>
    public GdtDatabase(string databasePath)
    {
        var settings = new SqliteConnectionStringBuilder
        {
            DataSource = Path.GetFullPath(databasePath),
            Mode       = SqliteOpenMode.ReadOnly,
            Pooling    = false
        };

        _connection = new SqliteConnection(settings.ConnectionString);
        _connection.Open();
    }

    /// <summary>
    /// Finds an entry by its definition type and stored name.
    /// </summary>
    /// <param name="gdf">The GDF name without its extension.</param>
    /// <param name="name">The asset name.</param>
    /// <returns>The matching entry, or null if absent.</returns>
    public GdtEntry? FindEntry(string gdf, string name)
    {
        using var command = EntryByName(gdf, name);
        return ReadEntry(command);
    }

    /// <summary>
    /// Finds an entry by its database ID.
    /// </summary>
    /// <param name="id">The entity ID, such as a derived entry's parent ID.</param>
    /// <returns>The matching entry, or null if absent.</returns>
    public GdtEntry? FindEntry(long id)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = EntryQuery + " WHERE e.PK_id = $id";
        command.Parameters.AddWithValue("$id", id);
        return ReadEntry(command);
    }

    /// <summary>
    /// Closes the database connection.
    /// </summary>
    public void Dispose()
    {
        _connection.Dispose();
    }

    internal bool Contains(string gdf, string name)
    {
        using var command = EntryByName(gdf, name.ToLowerInvariant());
        return command.ExecuteScalar() != null;
    }

    internal GdtEntry? FindEntry(Asset asset, IEnumerable<string> bundleTypes)
    {
        string name = asset.Type == "material" ? RemoveMaterialPrefix(asset.Name) : asset.Name;
        var gdfs    = asset.Type == "scriptbundle" ? bundleTypes : AssetTypes.GetValueOrDefault(asset.Type, [asset.Type]);
        return gdfs.Select(gdf => FindEntry(gdf, name)).FirstOrDefault(entry => entry != null);
    }

    internal IEnumerable<Asset> Search(string[] words)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = "SELECT e.name, g.name FROM _entity AS e JOIN _gdf AS g ON g.PK_id = e.FK_gdf ORDER BY e.name";
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            string name = reader.GetString(0);
            if (words.All(word => name.Contains(word, StringComparison.OrdinalIgnoreCase)))
            {
                yield return new Asset(reader.GetString(1), name);
            }
        }
    }

    private static string RemoveMaterialPrefix(string name)
    {
        int slash = name.IndexOf('/');
        return slash > 0 && MaterialPrefixes.Contains(name[..slash]) ? name[(slash + 1)..] : name;
    }

    private SqliteCommand EntryByName(string gdf, string name)
    {
        var command = _connection.CreateCommand();
        command.CommandText = EntryQuery + " WHERE e.name = $name AND g.name = $gdf";
        command.Parameters.AddWithValue("$name", name);
        command.Parameters.AddWithValue("$gdf", gdf);
        return command;
    }

    private GdtEntry? ReadEntry(SqliteCommand command)
    {
        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        long id        = reader.GetInt64(0);
        string name    = reader.GetString(1);
        string gdf     = reader.GetString(2);
        string path    = reader.GetString(3);
        int sequence   = reader.GetInt32(4);
        int endLine    = reader.GetInt32(5);
        long? parentId = reader.IsDBNull(6) ? null : reader.GetInt64(6);

        return new GdtEntry(id, name, gdf, path, sequence, endLine, parentId, ReadFields(gdf, id));
    }

    private IReadOnlyDictionary<string, object?> ReadFields(string gdf, long id)
    {
        using var command = _connection.CreateCommand();
        string table = gdf.Replace("\"", "\"\"");
        command.CommandText = $"SELECT * FROM \"{table}\" WHERE PK_id = $id";
        command.Parameters.AddWithValue("$id", id);

        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            throw new InvalidDataException($"Missing {gdf} data for entity {id}.");
        }

        var fields = new Dictionary<string, object?>(reader.FieldCount, StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < reader.FieldCount; i++)
        {
            string key = reader.GetName(i);
            if (key == "PK_id" || key.StartsWith('_'))
            {
                continue;
            }

            fields.Add(key, reader.IsDBNull(i) ? null : reader.GetValue(i));
        }

        return fields.AsReadOnly();
    }
}
