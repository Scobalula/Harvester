using Harvester.Gdt;
using Microsoft.VisualBasic.FileIO;

namespace Harvester.Files;

internal sealed class WeaponAttachments(string path, string weapon, List<FileReference> references, GdtDatabase database)
{
    private static readonly string[] LinkedWeaponFields = ["altWeapon", "DualWieldWeapon"];

    private readonly string _suffix = WeaponName.GetMode(weapon);
    private string _uniquePrefix    = string.Empty;

    public void Read()
    {
        Add("weapon", weapon);
        if (database.FindEntry(new Asset("weapon", weapon), []) is not { } entry)
        {
            return;
        }

        string prefix = entry.Text("attachmentUnique");
        _uniquePrefix = prefix.Length > 0 ? prefix : "au_" + weapon[..^_suffix.Length];

        var attachments = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var uniqueTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string name in ReadMappings())
        {
            string attachment = database.Contains("attachment", name + _suffix) ? name + _suffix : name;
            Add("attachment", attachment);
            if (database.FindEntry("attachment", attachment) is not { } attachmentEntry)
            {
                continue;
            }

            string type = attachmentEntry.Text("attachmentType");
            attachments[type] = attachment;
            if (AddUnique(attachment, type))
            {
                uniqueTypes.Add(type);
            }
        }

        if (attachments.Count == 0)
        {
            return;
        }

        Add("attachment", "defaultattachment");
        if (!AddUnique("none"))
        {
            Add("attachmentunique", $"{_uniquePrefix}_none");
        }

        foreach (string first in uniqueTypes)
        {
            foreach (string second in uniqueTypes.Where(type => type != first))
            {
                AddUnique($"{attachments[first]}+{attachments[second]}", $"{attachments[first]}+{second}", $"{first}+{attachments[second]}", $"{first}+{second}");
            }
        }
    }

    private IEnumerable<string> ReadMappings()
    {
        int separator = weapon.LastIndexOf('_');
        string key = separator < 0 ? string.Empty : weapon[..separator];
        using var parser = new TextFieldParser(path);
        parser.SetDelimiters(",");
        while (parser.ReadFields() is { } row)
        {
            if (row.Length > 1 && row[0].Equals(key, StringComparison.OrdinalIgnoreCase))
            {
                return row[1].ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            }
        }

        return [];
    }

    private bool AddUnique(params string[] names)
    {
        foreach (string name in names)
        {
            string unique = $"{_uniquePrefix}_{name}".ToLowerInvariant();
            if (database.FindEntry("attachmentunique", unique) is not { } entry)
            {
                continue;
            }

            Add("attachmentunique", unique);
            foreach (string field in LinkedWeaponFields)
            {
                if (entry.Text(field) is { Length: > 0 } linked)
                {
                    Add("weapon", WeaponName.WithMode(linked, _suffix));
                }
            }

            return true;
        }

        return false;
    }

    private void Add(string type, string name)
    {
        references.Add(new FileReference(path, weapon, new Asset(type, name), false));
    }
}
