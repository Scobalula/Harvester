namespace Harvester.Gdt;

internal sealed class BundleReferences(GdtDatabase database)
{
    private static readonly Dictionary<string, string> Fields = new()
    {
        ["cameraswitcher"] = "xcam",
        ["weapon"]         = "weapon"
    };

    private static readonly Dictionary<string, string?> Categories = new()
    {
        ["anim"]          = "xanim",
        ["bool"]          = null,
        ["bundle"]        = "scriptbundle",
        ["enum"]          = null,
        ["float"]         = null,
        ["fx"]            = "fx",
        ["ignore"]        = null,
        ["image"]         = "image",
        ["int"]           = null,
        ["material"]      = "material",
        ["playeranim"]    = "xanim",
        ["streamedimage"] = "image",
        ["xcam"]          = "xcam",
        ["xmodel"]        = "xmodel",
        ["xstring"]       = null
    };

    public string? Target(string key, string value)
    {
        string field = key.ToLowerInvariant();
        if (Fields.TryGetValue(field, out string? target) || Categories.TryGetValue(field.Split('_', 2)[0], out target))
        {
            return target;
        }

        if (field.Contains("surfacefxtable"))
        {
            return "surfacefxtable";
        }

        if (field.Contains("fx"))
        {
            return "fx";
        }

        if (field.Contains("rumble"))
        {
            return "rumble";
        }

        if (field.Contains("anim"))
        {
            return database.Contains("sanim", value) ? "sanim" : "xanim";
        }

        if (field.Contains("model") || field.Contains("aitype"))
        {
            if (database.Contains("aitype", value))
            {
                return "aitype";
            }

            return database.Contains("character", value) ? "character" : "xmodel";
        }

        if (field.Contains("bundle"))
        {
            return "scriptbundle";
        }

        return field.Contains("material") ? "material" : null;
    }
}
