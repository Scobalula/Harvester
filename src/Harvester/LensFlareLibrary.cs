using System.Globalization;
using System.Text;
using Harvester.Gdt;

namespace Harvester;

internal sealed class LensFlareLibrary(string sdk)
{
    private Dictionary<string, LensFlareSource>? _sources;

    public LensFlareSource? Find(string name)
    {
        _sources ??= ReadLibrary(Path.Combine(sdk, "share", "raw", "lensflares"));
        return _sources.GetValueOrDefault(name);
    }

    private static Dictionary<string, LensFlareSource> ReadLibrary(string directory)
    {
        var sources = new Dictionary<string, LensFlareSource>(StringComparer.OrdinalIgnoreCase);
        if (!Directory.Exists(directory))
        {
            return sources;
        }

        var uncheckedSources = new List<LensFlareSource>();
        foreach (string path in Directory.EnumerateFiles(directory, "*.klf").Order(StringComparer.OrdinalIgnoreCase))
        {
            var source = Read(path);
            if (source.Checksum == 0)
            {
                if (Guid.TryParseExact(source.Id, "D", out var id) && id != Guid.Empty)
                {
                    uncheckedSources.Add(source);
                }

                continue;
            }

            if (source.Checksum != ComputeChecksum(Path.GetFileNameWithoutExtension(path), source))
            {
                continue;
            }

            if (source.Id.Equals("missing", StringComparison.OrdinalIgnoreCase))
            {
                sources["missing"] = source;
            }
            else if (Guid.TryParseExact(source.Id, "D", out var id) && id != Guid.Empty)
            {
                sources.TryAdd(source.Id, source);
            }
        }

        foreach (var source in uncheckedSources.OrderBy(source => source.Path, StringComparer.Ordinal))
        {
            sources.TryAdd(source.Id, source);
        }

        return sources;
    }

    private static LensFlareSource Read(string path)
    {
        var tokens = new SourceTokens(File.ReadAllText(path), "{}[]");
        while (tokens.MoveNext() && !tokens.Is("{"))
        {
        }

        string name = string.Empty;
        string id = string.Empty;
        string grime = "fxt_lf_grime_dusty_01";
        uint checksum = 0;
        bool export = true;
        long count = 0;
        var textures = new List<string>();
        while (tokens.MoveNext() && !tokens.Is("}"))
        {
            string field = tokens.Value;
            ReadValue(tokens, path);
            switch (field)
            {
                case "name":
                    name = tokens.Value;
                    break;
                case "uuid":
                    id = tokens.Value;
                    break;
                case "grimeName":
                    grime = tokens.Value;
                    break;
                case "checksum":
                    checksum = ReadNumber(tokens, path);
                    break;
                case "exportable":
                    export = tokens.Value != "0";
                    break;
                case "elems":
                    count = ReadElements(tokens, path, textures);
                    break;
            }
        }

        if (!tokens.Is("}"))
        {
            throw new InvalidDataException($"Unterminated lens flare in '{path}'.");
        }

        if (!export || count is 0 or > ushort.MaxValue)
        {
            grime = string.Empty;
            textures.Clear();
        }

        return new LensFlareSource(path, name, id, checksum, grime, textures);
    }

    private static long ReadElements(SourceTokens tokens, string path, List<string> textures)
    {
        if (!tokens.Is("["))
        {
            throw new InvalidDataException($"Expected lens flare elements in '{path}'.");
        }

        int elements = 0;
        long total = 0;
        while (tokens.MoveNext() && tokens.Is("{"))
        {
            uint count = 1;
            bool export = true;
            string texture = "$white";
            while (tokens.MoveNext() && !tokens.Is("}"))
            {
                string field = tokens.Value;
                ReadValue(tokens, path);
                switch (field)
                {
                    case "textureName":
                        texture = tokens.Value;
                        break;
                    case "count":
                        count = ReadNumber(tokens, path);
                        break;
                    case "exportable":
                        export = tokens.Value != "0";
                        break;
                    default:
                        if (tokens.Is("["))
                        {
                            while (tokens.MoveNext() && !tokens.Is("]"))
                            {
                            }
                        }

                        break;
                }
            }

            if (elements++ < 255 && export)
            {
                total += count;
                textures.Add(texture);
            }
        }

        if (!tokens.Is("]"))
        {
            throw new InvalidDataException($"Unterminated lens flare elements in '{path}'.");
        }

        return total;
    }

    private static void ReadValue(SourceTokens tokens, string path)
    {
        if (!tokens.MoveNext() || tokens.Is("}") || tokens.Is("]"))
        {
            throw new InvalidDataException($"Missing lens flare value in '{path}' at line {tokens.Line}.");
        }
    }

    private static uint ReadNumber(SourceTokens tokens, string path)
    {
        if (!long.TryParse(tokens.Value, CultureInfo.InvariantCulture, out long value))
        {
            throw new InvalidDataException($"Invalid lens flare number in '{path}' at line {tokens.Line}.");
        }

        return unchecked((uint)value);
    }

    private static uint ComputeChecksum(string stem, LensFlareSource source)
    {
        uint hash = 5381;
        foreach (string value in new[] { stem, source.Name, source.Id })
        {
            foreach (byte valueByte in Encoding.UTF8.GetBytes(value))
            {
                uint lower = valueByte is >= (byte)'A' and <= (byte)'Z' ? (uint)(valueByte + 32) : valueByte;
                hash = unchecked(hash * 33 + lower);
            }
        }

        return hash;
    }
}
