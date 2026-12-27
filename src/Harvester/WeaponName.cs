namespace Harvester;

internal static class WeaponName
{
    private static readonly string[] Modes = ["_mp", "_cp", "_zm"];

    public static string GetMode(string weapon)
    {
        return Modes.FirstOrDefault(mode => weapon.EndsWith(mode, StringComparison.OrdinalIgnoreCase), string.Empty);
    }

    public static string WithMode(string weapon, string mode)
    {
        return GetMode(weapon).Length > 0 ? weapon : weapon + mode;
    }
}
