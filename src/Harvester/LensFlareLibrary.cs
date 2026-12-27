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

        long count = 0;
        var fields = new Dictionary<string, string>(StringComparer.Ordinal);
        var textures = new List<string>();
        while (tokens.MoveNext() && !tokens.Is("}"))
        {
            string field = tokens.Value;
            ReadValue(tokens, path);
            if (field == "elems")
            {
                count = ReadElements(tokens, path, textures);
            }
            else
            {
                fields[field] = tokens.Value;
            }
        }

        if (!tokens.Is("}"))
        {
            throw new InvalidDataException($"Unterminated lens flare in '{path}'.");
        }

        string name   = fields.GetValueOrDefault("name", string.Empty);
        string id     = fields.GetValueOrDefault("uuid", string.Empty);
        string grime  = fields.GetValueOrDefault("grimeName", "fxt_lf_grime_dusty_01");
        uint checksum = ReadNumber(fields.GetValueOrDefault("checksum", "0"), path);
        if (!IsExported(fields) || count is 0 or > ushort.MaxValue)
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
            var fields = new Dictionary<string, string>(StringComparer.Ordinal);
            while (tokens.MoveNext() && !tokens.Is("}"))
            {
                string field = tokens.Value;
                ReadValue(tokens, path);
                fields[field] = tokens.Value;
                if (tokens.Is("["))
                {
                    while (tokens.MoveNext() && !tokens.Is("]"))
                    {
                    }
                }
            }

            uint count = ReadNumber(fields.GetValueOrDefault("count", "1"), path);
            if (elements++ < 255 && IsExported(fields))
            {
                total += count;
                textures.Add(fields.GetValueOrDefault("textureName", "$white"));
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

    private static bool IsExported(Dictionary<string, string> fields)
    {
        return fields.GetValueOrDefault("exportable") != "0";
    }

    private static uint ReadNumber(string text, string path)
    {
        if (!long.TryParse(text, CultureInfo.InvariantCulture, out long value))
        {
            throw new InvalidDataException($"Invalid lens flare number '{text}' in '{path}'.");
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
