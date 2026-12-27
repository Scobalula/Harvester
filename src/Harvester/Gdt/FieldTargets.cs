using System.Text.Json;

namespace Harvester.Gdt;

internal sealed class FieldTargets(GdtDatabase database, IReadOnlySet<string> bundleTypes)
{
    private static readonly Dictionary<string, Dictionary<string, string>> Tables = LoadTables();
    private readonly BundleReferences _bundles = new(database);

    public string? Find(string table, GdtField field)
    {
        string? target = Tables.GetValueOrDefault(table)?.GetValueOrDefault(field.Pattern);
        if (target == null && field.Value != "0" && bundleTypes.Contains(table))
        {
            target = _bundles.Target(field.Key, field.Value);
        }

        return target;
    }

    private static Dictionary<string, Dictionary<string, string>> LoadTables()
    {
        using var stream = typeof(FieldTargets).Assembly.GetManifestResourceStream(typeof(FieldTargets), "References.json")!;
        var groups = JsonSerializer.Deserialize(stream, ReferencesContext.Default.DictionaryStringDictionaryStringStringArray)!;
        var tables = new Dictionary<string, Dictionary<string, string>>();
        foreach (var (table, targets) in groups)
        {
            var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var (target, patterns) in targets)
            {
                foreach (string pattern in patterns)
                {
                    fields.Add(pattern, target);
                }
            }

            tables.Add(table, fields);
        }

        return tables;
    }
}
