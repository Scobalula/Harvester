using Harvester.Stock;
using Microsoft.Data.Sqlite;

namespace Harvester.Catalogue;

internal static class CatalogueBuilder
{
    public static async Task<string> BuildAsync(string sdk, InstalledDepot[] depots, Func<InstalledDepot, CatalogueWriter, Task> index)
    {
        string path = StockCatalogue.CataloguePath(sdk);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temporary = path + "." + Guid.NewGuid();
        try
        {
            using (var connection = SqliteRuntime.Connect(temporary, SqliteOpenMode.ReadWriteCreate))
            {
                using var transaction = connection.BeginTransaction();
                using var writer = new CatalogueWriter(sdk, transaction);
                foreach (var depot in depots)
                {
                    await index(depot, writer);
                }

                using var manifest = File.OpenRead(InstalledDepot.ManifestPath(sdk));
                if (!InstalledDepot.Read(sdk).SequenceEqual(depots))
                {
                    throw new InvalidDataException("Installed depots changed during catalogue generation.");
                }

                writer.Complete(manifest);
                transaction.Commit();
            }

            File.Move(temporary, path, true);
            return path;
        }
        finally
        {
            File.Delete(temporary);
        }
    }
}
