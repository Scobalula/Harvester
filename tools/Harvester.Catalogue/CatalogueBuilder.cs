namespace Harvester.Catalogue;

internal static class CatalogueBuilder
{
    public static async Task BuildAsync(string sdk, string output, InstalledDepot[] depots, Func<InstalledDepot, CatalogueWriter, Task> index)
    {
        var writer = new CatalogueWriter(sdk);
        foreach (var depot in depots)
        {
            await index(depot, writer);
        }

        if (!InstalledDepot.Read(sdk).SequenceEqual(depots))
        {
            throw new InvalidDataException("Installed depots changed during catalogue generation.");
        }

        string temporary = output + "." + Guid.NewGuid();
        try
        {
            using (var stream = File.Create(temporary))
            {
                writer.Write(stream);
            }

            File.Move(temporary, output, true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }
}
