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
string catalogue = Path.Combine(directory.FullName, "test.bin");
try
{
    File.WriteAllText(manifest, """
        "AppState"
        {
            "appid" "455130"
            "installdir" "sdk"
            "InstalledDepots"
            {
                "499270"
                {
                    "manifest" "456"
                }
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
    await CatalogueBuilder.BuildAsync(sdk, catalogue, depots, async (depot, writer) =>
    {
        await writer.AddAsync("mixed.gdt", bytes.Length, SHA1.HashData(bytes), () => Task.FromResult(bytes));
        if (depot.Id == 499270)
        {
            await writer.AddAsync("duplicate.gdt", bytes.Length, SHA1.HashData(bytes), () => Task.FromResult(bytes));
        }

        await writer.AddAsync("other.gdt", 3, SHA1.HashData("{ }"u8), () => throw new Exception("Unexpected download."));
    });

    using (var stream = File.OpenRead(catalogue))
    {
        var stock = new StockCatalogue(sdk, new StockIndex(stream));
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

    File.Delete(manifest);
    File.Delete(catalogue);

    var embedded = new StockCatalogue(sdk);
    string graph = Path.Combine(sdk, "share", "raw", "accuracy", "aivsai", "smg.accu");
    Directory.CreateDirectory(Path.GetDirectoryName(graph)!);
    File.WriteAllText(graph, "changed");
    if (embedded.Classify(graph) != StockStatus.Modified || embedded.Classify(path) != StockStatus.Custom)
    {
        throw new Exception("Embedded file lookup failed.");
    }

    File.WriteAllText(path, """{ "reticle_side_small" ("image.gdf") { "baseImage" "changed" } }""");
    var reticle = new GdtEntry(1, "reticle_side_small", "image", path, 0, 1, null, new Dictionary<string, object?>());
    if (embedded.Classify(GdtSource.Read(path, [reticle]).Single()) != StockStatus.Modified)
    {
        throw new Exception("Embedded definition lookup failed.");
    }

    Console.WriteLine("Catalogue checks passed.");
}
finally
{
    directory.Delete(true);
}
