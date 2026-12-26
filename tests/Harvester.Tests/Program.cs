using System.Security.Cryptography;
using System.Text;
using Harvester.Catalogue;
using Harvester.Gdt;
using Harvester.Stock;

if (args.Length == 1)
{
    var installed = InstalledDepot.Read(args[0]);
    Console.WriteLine(string.Join(", ", installed.Select(item => item.Manifest)));
    int count = 0;
    foreach (string path in Directory.EnumerateFiles(Path.Combine(args[0], "source_data"), "*.gdt", SearchOption.AllDirectories))
    {
        count += GdtDefinition.Parse(File.ReadAllText(path), path).Count();
    }

    Console.WriteLine($"Parsed {count} installed definitions.");
}

var directory = Directory.CreateTempSubdirectory();
string sdk = Directory.CreateDirectory(Path.Combine(directory.FullName, "common", "sdk")).FullName;
string manifest = Path.Combine(directory.FullName, "appmanifest_455130.acf");
string? catalogue = null;
try
{
    File.WriteAllText(manifest, """
        "AppState"
        {
            "appid" "455130"
            "installdir" "sdk"
            "InstalledDepots"
            {
                "455131"
                {
                    "manifest" "123"
                }
            }
        }
        """);

    const string original = """
        {
            "base" ("image.gdf") { "key" "a \"quoted\" } value" }
            "child" ["base"] { "path" "one" }
        }
        """;

    string mixed = original.Replace("one", "two").TrimEnd('}') + "/* comment */ \"extra\" (\"image.gdf\") { }\n}";
    string path = Path.Combine(sdk, "mixed.gdt");
    File.WriteAllText(path, mixed);
    File.WriteAllText(Path.Combine(sdk, "other.gdt"), "{ }");
    var bytes = Encoding.UTF8.GetBytes(original);
    var depots = InstalledDepot.Read(sdk);
    catalogue = await CatalogueBuilder.BuildAsync(sdk, depots, async (_, writer) =>
    {
        await writer.AddAsync("mixed.gdt", bytes.Length, SHA1.HashData(bytes), () => Task.FromResult(bytes));
        await writer.AddAsync("duplicate.gdt", bytes.Length, SHA1.HashData(bytes), () => Task.FromResult(bytes));
        await writer.AddAsync("other.gdt", 3, SHA1.HashData("{ }"u8), () => throw new Exception("Unexpected download."));
    });

    using (var stock = StockCatalogue.Open(sdk) ?? throw new Exception("No catalogue."))
    {
        var entries = GdtDefinition.Parse(mixed, path).Select(item => new GdtEntry(item.Start, item.Name, "image", path, 0, item.End, item.Derived ? 2 : null, new Dictionary<string, object?>()));
        var statuses = GdtSource.Read(path, entries).Select(stock.Classify);
        if (!statuses.SequenceEqual([StockStatus.Stock, StockStatus.Modified, StockStatus.Custom]))
        {
            throw new Exception("Incorrect mixed GDT classification.");
        }

        if (stock.Classify(path) != StockStatus.Modified || stock.Classify(Path.Combine(sdk, "other.gdt")) != StockStatus.Stock)
        {
            throw new Exception("Incorrect file classification.");
        }
    }

    File.WriteAllText(manifest, File.ReadAllText(manifest).Replace("123", "124"));
    if (StockCatalogue.Open(sdk) != null)
    {
        throw new Exception("Accepted stale catalogue.");
    }

    Console.WriteLine("Catalogue checks passed.");
}
finally
{
    if (catalogue != null)
    {
        File.Delete(catalogue);
    }

    directory.Delete(true);
}
