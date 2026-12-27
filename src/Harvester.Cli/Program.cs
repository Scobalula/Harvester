using Harvester;
using Harvester.Stock;

if (args.Length < 2 || args.Contains("--help"))
{
    Console.WriteLine("Usage: Harvester.Cli <sdk> [--project <path>] [--language <language>] [--class <name>] [ignore,zone] type,name ...");
    return args.Contains("--help") ? 0 : 1;
}

try
{
    string sdk        = args[0];
    string project    = sdk;
    string language   = "all";
    string? zoneClass = null;

    var catalogue = new StockCatalogue(sdk);
    var requests  = new List<string>();

    for (int i = 1; i < args.Length; i++)
    {
        switch (args[i])
        {
            case "--project" when i + 1 < args.Length:
                project = args[++i];
                break;
            case "--language" when i + 1 < args.Length:
                language = args[++i];
                break;
            case "--class" when i + 1 < args.Length:
                zoneClass = args[++i];
                break;
            default:
                requests.Add(args[i]);
                break;
        }
    }

    if (requests.Count == 0)
    {
        throw new FormatException("Specify at least one asset.");
    }

    if (zoneClass == null && requests.Any(request => request.StartsWith("include,", StringComparison.OrdinalIgnoreCase)))
    {
        zoneClass = "zm_mod_level";
    }

    if (zoneClass != null)
    {
        requests.Insert(0, $">class,{zoneClass}");
    }

    var resolver = new AssetResolver(sdk, project, language);
    var result = resolver.Resolve(requests);
    var references = result.References.ToLookup(reference => reference.EntryId);
    foreach (var source in result.Definitions)
    {
        var entry = source.Entry;
        Console.WriteLine($"{entry.Gdf},{entry.Name}  {entry.SourcePath}:{source.StartLine}-{entry.EndLine}  [{catalogue.Classify(source)}]");
        if (source.ParentName != null)
        {
            Console.WriteLine($"  parent -> {source.ParentName}");
        }

        foreach (var reference in references[entry.Id])
        {
            string label = reference.IsSourceOnly ? " (source only)" : string.Empty;
            Console.WriteLine($"  {reference.Field} -> {reference.Target}{label}");
        }
    }

    foreach (var ignored in result.Ignored)
    {
        Console.WriteLine($"Ignored {ignored}");
    }

    foreach (var asset in result.MissingOptional)
    {
        Console.Error.WriteLine($"Warning — missing optional dependency {asset}");
    }

    foreach (var missing in result.Missing)
    {
        Console.Error.WriteLine($"Unresolved {missing}");
    }

    int missingFiles = 0;
    var fileReferences = result.FileReferences.ToLookup(reference => (reference.Owner, reference.Source));
    foreach (var file in result.Files)
    {
        string label = file.RequiresParsing ? "Pending parse" : "Source";
        if (!File.Exists(file.Path))
        {
            missingFiles++;
            Console.Error.WriteLine($"Missing file {file.Owner}  {file.Path}");
        }
        else
        {
            Console.WriteLine($"{label} {file.Owner}  [{catalogue.Classify(file.Path)}] {file.Path}");
            foreach (var reference in fileReferences[(file.Owner, file.Path)])
            {
                Console.WriteLine($"  {reference.Field} -> {reference.Target}");
            }
        }
    }

    Console.WriteLine($"{result.Definitions.Count} definitions, {result.Files.Count} files, {result.Ignored.Count} ignored, {result.Missing.Count} unresolved, {missingFiles} missing files, {result.MissingOptional.Count} warnings");
    return result.Missing.Count == 0 && missingFiles == 0 ? 0 : 2;
}
catch (Exception error) when (error is IOException or InvalidDataException or FormatException or ArgumentException or UnauthorizedAccessException or System.Data.Common.DbException)
{
    Console.Error.WriteLine(error.Message);
    return 1;
}
