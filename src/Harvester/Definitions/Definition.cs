using Harvester.Gdt;

namespace Harvester.Definitions;

internal class Definition(FieldTargets targets)
{
    public virtual bool ReadsParents => true;

    public virtual bool IsOptional(Asset target)
    {
        return false;
    }

    public virtual DefinitionContents Read(Asset owner, GdtEntry entry)
    {
        var contents = new DefinitionContents();
        if (entry.Text("csvInclude") is { Length: > 0 } package)
        {
            contents.Package = package;
        }

        foreach (var (key, value) in entry.Fields)
        {
            if (value is not string text || string.IsNullOrWhiteSpace(text) || text.EndsWith('\\') || text.EndsWith('/'))
            {
                continue;
            }

            var field = new GdtField(key, text);
            string? target = targets.Find(GetTable(entry), field);
            if (target != null && IsUsed(entry, field, target))
            {
                contents.References.Add(new AssetReference(entry.Id, key, new Asset(target, GetTargetName(entry, field, target))));
            }
        }

        return contents;
    }

    protected virtual string GetTable(GdtEntry entry)
    {
        return entry.Gdf;
    }

    protected virtual bool IsUsed(GdtEntry entry, GdtField field, string target)
    {
        return true;
    }

    protected virtual string GetTargetName(GdtEntry entry, GdtField field, string target)
    {
        return field.Value;
    }
}
