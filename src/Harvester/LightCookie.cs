using System.Text;

namespace Harvester;

internal static class LightCookie
{
    public static bool IsUsed(string? type, string? name)
    {
        return type == "PRIMARY_SPOT" && !string.IsNullOrWhiteSpace(name) && !name.Equals("white_light", StringComparison.OrdinalIgnoreCase) && Encoding.UTF8.GetByteCount(name) <= 63;
    }
}
