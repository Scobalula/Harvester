namespace Harvester;

internal static class SourceText
{
    public static string Read(string path)
    {
        string text = File.ReadAllText(path);
        int end = text.IndexOf('\0');
        return end < 0 ? text : text[..end];
    }
}
