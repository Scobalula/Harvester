using Microsoft.Data.Sqlite;

namespace Harvester;

internal static class SqliteRuntime
{
    static SqliteRuntime()
    {
        SQLitePCL.raw.SetProvider(new SQLitePCL.SQLite3Provider_e_sqlite3());
    }

    public static SqliteConnection Connect(string path, SqliteOpenMode mode)
    {
        var settings = new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode       = mode,
            Pooling    = false
        };

        var connection = new SqliteConnection(settings.ConnectionString);
        connection.Open();
        return connection;
    }
}
