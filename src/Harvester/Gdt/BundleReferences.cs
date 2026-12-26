namespace Harvester.Gdt;

internal sealed class BundleReferences(GdtDatabase database)
{
    public string? Target(string key, string value)
    {
        string field    = key.ToLowerInvariant();
        string category = field.Split('_', 2)[0];
        switch (category)
        {
            case "ignore" or "xstring" or "bool" or "int" or "enum" or "float":
                return null;
            case "image" or "streamedimage":
                return "image";
            case "anim" or "playeranim":
                return "xanim";
            case "xcam" or "xmodel" or "fx" or "material":
                return category;
            case "bundle":
                return "scriptbundle";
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

        return field switch
        {
            "weapon" => "weapon",
            "cameraswitcher" => "xcam",
            _ when field.Contains("bundle") => "scriptbundle",
            _ when field.Contains("material") => "material",
            _ => null
        };
    }
}
