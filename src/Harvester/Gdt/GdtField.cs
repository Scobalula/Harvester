namespace Harvester.Gdt;

internal static class GdtField
{
    private static readonly string[] Channels = ["red", "green", "blue", "alpha"];

    public static string Pattern(string key, out int firstIndex)
    {
        var pattern = new System.Text.StringBuilder(key.Length);
        firstIndex = -1;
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

        return pattern.ToString();
    }

    public static bool IsActive(GdtEntry entry, string key, string pattern, int firstIndex)
    {
        if (!pattern.Contains('#'))
        {
            return true;
        }

        string? count = entry.Gdf switch
        {
            "charactercustomizationtable" or "playerbodytype" or "maptable" or "medaltable" or "objectivelist" or "accoladelist" or "collectiblelist" or "gallery_imagelist" or "medalcase" or "trainingsimratinglist" => pattern.TrimEnd('#') + "Count",
            "tagfx" => "tagFXItemCount",
            "vehicle" when pattern == "lightfxname#" => "lightFx_numslots",
            _ => null
        };

        if (count != null && entry.Fields.ContainsKey(count))
        {
            return firstIndex <= entry.Number(count);
        }

        switch (entry.Gdf)
        {
            case "postfxbundle":
            case "duprenderbundle":
                return int.Parse(key.AsSpan(1, 2)) < entry.Number("num_stages");
            case "playerbodystyle" or "playerhelmetstyle" when pattern == "color_#_#":
                string[] parts = key.Split('_');
                int accent = int.Parse(parts[1]);
                return accent <= entry.Number("accentColorCount") && int.Parse(parts[2]) <= entry.Number($"accentColor{accent}OptionsCount");
            case "customizationcolor":
                return IsActiveColor(entry, key);
            default:
                return true;
        }
    }

    public static int ReadIntegerPrefix(string value)
    {
        var text = value.AsSpan().TrimStart();
        int start = text.Length > 0 && text[0] is '+' or '-' ? 1 : 0;
        int number = 0;
        for (int i = start; i < text.Length && char.IsAsciiDigit(text[i]); i++)
        {
            number = unchecked(number * 10 + (text[i] - '0'));
        }

        return start == 1 && text[0] == '-' ? unchecked(-number) : number;
    }

    public static string? NoteTarget(GdtEntry entry, string key)
    {
        if (key.EndsWith("actionparam2", StringComparison.OrdinalIgnoreCase) && entry.Text(key[..^1] + "1") == "postfx::PlayPostFxBundle")
        {
            return "postfxbundle";
        }

        bool siege    = entry.Gdf == "sanim";
        string suffix = siege ? "param" : "actionparam1";
        if (!key.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        string action = entry.Text(key[..^suffix.Length] + "action").ToLowerInvariant();
        if (action.Contains("fx"))
        {
            if (action.Contains("impact fx"))
            {
                return "entityfximpacts";
            }

            return action.Contains("tagfx set") ? "tagfx" : "fx";
        }

        return action switch
        {
            "rumble" => "rumble",
            "spawn light" => "lightdescription",
            "attach weapon" or "detach weapon" => "weapon",
            _ when action.Contains("model") => "xmodel",
            _ => null
        };
    }

    private static bool IsActiveColor(GdtEntry entry, string key)
    {
        string[] parts = key.Split('_');
        int part = int.Parse(parts[0].AsSpan(1));
        if (part > entry.Number("numParts"))
        {
            return false;
        }

        string prefix = parts[0] + "_";
        int bases = entry.Number(prefix + "numBaseMaterials");
        if (parts[1].Length != 2 || parts[1][0] != 'c')
        {
            return int.Parse(parts[^1]) <= bases;
        }

        int channel = int.Parse(parts[1].AsSpan(1));
        bool hasMask = Enumerable.Range(1, bases).Any(i => entry.Text(prefix + "camo_mask_" + i).Length > 0);
        return hasMask ? entry.Number(prefix + "mask_" + Channels[channel]) != 0 : channel == 0;
    }
}
