using Microsoft.Data.Sqlite;

namespace Harvester.Gdt;

/// <summary>
/// Reads entries from the SDK's GDT database. Use one instance per worker.
/// </summary>
public sealed class GdtDatabase : IDisposable
{
    private static readonly string EntryQuery;
    private readonly SqliteConnection _connection;

    internal static IReadOnlyList<string> WeaponTypes { get; } = ["bulletweapon", "dualwieldprojectileweapon", "dualwieldweapon", "gasweapon", "grenadeweapon", "meleeweapon", "projectileweapon", "turretweapon", "cybercomweapon"];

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
        string name = asset.Name;
        switch (asset.Type)
        {
            case "scriptbundle":
            case "weapon":
            case "weaponfull":
                var candidates = asset.Type == "scriptbundle" ? bundleTypes : WeaponTypes;
                foreach (string type in candidates)
                {
                    if (FindEntry(type, name) is { } entry)
                    {
                        return entry;
                    }
                }

                return null;
            case "weaponcamo":
                return FindEntry("weaponcamotable", name) ?? FindEntry("weaponcamo", name);
            case "customizationtable":
            case "customizationtable_feimages":
                return FindEntry("charactercustomizationtable", name);
            case "customizationtablecolor":
                return FindEntry("customizationcolor", name);
            case "maptableloadingimages":
                return FindEntry("maptable", name);
            case "material":
                int slash = name.IndexOf('/');
                if (slash > 0 && name[..slash] is "mc" or "wc" or "ei" or "el" or "ec" or "mcs" or "vd" or "vdd")
                {
                    name = name[(slash + 1)..];
                }

                return FindEntry("material", name);
            case "lensflaredef":
                return FindEntry("lensflare", name);
            case "image":
                return FindEntry("image", name) ?? FindEntry("light", name) ?? FindEntry("emblem", name);
            default:
                return FindEntry(asset.Type, name);
        }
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
