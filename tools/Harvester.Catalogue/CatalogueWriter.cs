using System.Security.Cryptography;
using Harvester.Gdt;
using Microsoft.Data.Sqlite;

namespace Harvester.Catalogue;

internal sealed class CatalogueWriter : IDisposable
{
    private readonly string _sdk;
    private readonly SqliteTransaction _transaction;
    private readonly SqliteCommand _file;
    private readonly List<GdtDefinition> _definitions = [];

    public CatalogueWriter(string sdk, SqliteTransaction transaction)
    {
        _sdk              = sdk;
        _transaction      = transaction;
        _file             = transaction.Connection!.CreateCommand();
        _file.Transaction = transaction;

        using var stream = typeof(CatalogueWriter).Assembly.GetManifestResourceStream(typeof(CatalogueWriter), "Schema.sql")!;
        using var reader = new StreamReader(stream);
        _file.CommandText = reader.ReadToEnd();
        _file.ExecuteNonQuery();

        _file.CommandText = "INSERT OR IGNORE INTO files VALUES ($path, $size, $hash)";
        _file.Parameters.Add("$path", SqliteType.Text);
        _file.Parameters.Add("$size", SqliteType.Integer);
        _file.Parameters.Add("$hash", SqliteType.Blob);
    }

    public async Task AddAsync(string path, long size, byte[] hash, Func<Task<byte[]>> download)
    {
        path = path.Replace('\\', '/');
        if (Path.IsPathRooted(path) || path.Split('/').Contains("..") || hash.Length != 20)
        {
            throw new InvalidDataException($"Invalid manifest entry {path}.");
        }

        _file.Parameters["$path"].Value = path;
        _file.Parameters["$size"].Value = size;
        _file.Parameters["$hash"].Value = hash;
        _file.ExecuteNonQuery();

        if (!path.EndsWith(".gdt", StringComparison.OrdinalIgnoreCase) || size == 0)
        {
            return;
        }

        string local = Path.Combine(_sdk, path);
        byte[] bytes = File.Exists(local) && new FileInfo(local).Length == size ? File.ReadAllBytes(local) : [];
        if (!SHA1.HashData(bytes).AsSpan().SequenceEqual(hash))
        {
            bytes = await download();
            if (bytes.LongLength != size || !SHA1.HashData(bytes).AsSpan().SequenceEqual(hash))
            {
                throw new InvalidDataException($"Steam content mismatch for {path}.");
            }
        }

        using var reader = new StreamReader(new MemoryStream(bytes));
        _definitions.AddRange(GdtDefinition.Parse(reader.ReadToEnd(), path));
    }

    public void Complete(FileStream manifest)
    {
        using var command = _transaction.Connection!.CreateCommand();
        command.Transaction = _transaction;
        command.CommandText = "INSERT INTO installation VALUES ($path, $hash)";
        command.Parameters.AddWithValue("$path", manifest.Name);
        command.Parameters.AddWithValue("$hash", SHA256.HashData(manifest));
        command.ExecuteNonQuery();

        command.CommandText = "INSERT INTO definitions VALUES ($name, $gdf, $hash)";
        command.Parameters.Clear();
        command.Parameters.Add("$name", SqliteType.Text);
        command.Parameters.Add("$gdf", SqliteType.Text);
        command.Parameters.Add("$hash", SqliteType.Text);

        var names = _definitions.DistinctBy(item => new { item.Name, item.Derived, item.Target }).ToLookup(item => item.Name, StringComparer.OrdinalIgnoreCase);
        foreach (var definition in _definitions)
        {
            var root = definition;
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            while (root.Derived && seen.Add(root.Target))
            {
                var parents = names[root.Target];
                if (parents.Count() != 1)
                {
                    break;
                }

                root = parents.First();
            }

            command.Parameters["$name"].Value = definition.Name;
            command.Parameters["$gdf"].Value  = root.Derived ? DBNull.Value : Path.GetFileNameWithoutExtension(root.Target);
            command.Parameters["$hash"].Value = definition.Fingerprint;
            command.ExecuteNonQuery();
        }
    }

    public void Dispose()
    {
        _file.Dispose();
    }
}
