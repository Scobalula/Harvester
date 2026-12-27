using System.Text;

namespace Harvester.Gdt;

internal sealed class GdtField
{
    public string Key { get; }
    public string Value { get; }
    public string Pattern { get; }
    public int Index { get; }
    public bool IsIndexed => Index >= 0;

    public GdtField(string key, string value)
    {
        Key   = key;
        Value = value;

        var pattern = new StringBuilder(key.Length);
        int firstIndex = -1;
        for (int i = 0; i < key.Length;)
        {
            if (!char.IsAsciiDigit(key[i]))
            {
                pattern.Append(char.ToLowerInvariant(key[i++]));
                continue;
            }

            int start = i++;
            while (i < key.Length && char.IsAsciiDigit(key[i]))
            {
                i++;
            }

            if (firstIndex < 0 && !int.TryParse(key.AsSpan(start, i - start), out firstIndex))
            {
                firstIndex = int.MaxValue;
            }

            pattern.Append('#');
        }

        Pattern = pattern.ToString();
        Index   = firstIndex;
    }

    public bool IsWithinCount(GdtEntry entry, string countField)
    {
        return !IsIndexed || !entry.Fields.ContainsKey(countField) || Index <= entry.Number(countField);
    }
}
