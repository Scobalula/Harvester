namespace Harvester.Files;

internal static class SoundLanguage
{
    private static readonly HashSet<string> Codes = ["all", "en", "fr", "fc", "ge", "it", "es", "br", "ru", "ko", "fj", "bp", "ms", "ea", "he"];
    private static readonly Dictionary<string, string> Languages = new(StringComparer.OrdinalIgnoreCase)
    {
        ["english"]            = "en",
        ["polish"]             = "en",
        ["japanese"]           = "en",
        ["czech"]              = "en",
        ["traditionalchinese"] = "en",
        ["simplifiedchinese"]  = "en",
        ["englishgerman"]      = "en",
        ["englishjapanese"]    = "en",
        ["french"]             = "fr",
        ["frenchcan"]          = "fc",
        ["german"]             = "ge",
        ["austrian"]           = "ge",
        ["italian"]            = "it",
        ["spanish"]            = "es",
        ["british"]            = "br",
        ["russian"]            = "ru",
        ["korean"]             = "ko",
        ["fulljapanese"]       = "fj",
        ["portuguese"]         = "bp",
        ["mexicanspanish"]     = "ms",
        ["arabic"]             = "ea",
        ["englisharabic"]      = "ea",
        ["hebrew"]             = "he"
    };

    public static string Code(string language)
    {
        return Languages.GetValueOrDefault(language, language.ToLowerInvariant());
    }

    public static string ZoneName(string name)
    {
        return HasCode(name) ? name[..name.LastIndexOf('.')] : name;
    }

    public static string BankCode(string name, string language)
    {
        return HasCode(name) ? name[(name.LastIndexOf('.') + 1)..] : Code(language);
    }

    private static bool HasCode(string name)
    {
        int separator = name.LastIndexOf('.');
        return separator > 0 && Codes.Contains(name[(separator + 1)..]);
    }
}
