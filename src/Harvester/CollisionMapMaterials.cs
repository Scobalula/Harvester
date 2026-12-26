using System.Globalization;
using Harvester.Gdt;

namespace Harvester;

internal static class CollisionMapMaterials
{
    public static IEnumerable<string> Read(string path)
    {
        var tokens = new SourceTokens(FileDependencies.ReadText(path), "{}()");
        if (!tokens.MoveNext() || !tokens.Is("iwmap") || !tokens.MoveNext() || !tokens.Is("4"))
        {
            throw new InvalidDataException($"Unsupported collision map header in '{path}'.");
        }

        while (tokens.MoveNext() && !tokens.Is("{"))
        {
            if (tokens.Is("fx_exploders"))
            {
                SkipExploders(tokens, path);
            }
        }

        if (!tokens.Is("{"))
        {
            yield break;
        }

        int depth = 1;
        while (tokens.MoveNext())
        {
            if (tokens.Is("{"))
            {
                depth++;
            }
            else if (tokens.Is("}"))
            {
                if (--depth == 0)
                {
                    yield break;
                }
            }
            else if (depth == 2 && tokens.Is("("))
            {
                ReadPoint(tokens, path);
                for (int i = 0; i < 2; i++)
                {
                    if (!tokens.MoveNext() || !tokens.Is("("))
                    {
                        throw new InvalidDataException($"Expected a brush point in '{path}' at line {tokens.Line}.");
                    }

                    ReadPoint(tokens, path);
                }

                yield return ReadMaterial(tokens, path);
            }
            else if (depth == 2 && tokens.Is("matName"))
            {
                yield return ReadMaterial(tokens, path);
            }
        }

        if (depth != 0)
        {
            throw new InvalidDataException($"Unterminated collision map in '{path}'.");
        }
    }

    private static void SkipExploders(SourceTokens tokens, string path)
    {
        if (!tokens.MoveNext() || !tokens.Is("{"))
        {
            throw new InvalidDataException($"Expected an exploder block in '{path}'.");
        }

        int depth = 1;
        while (tokens.MoveNext())
        {
            if (tokens.Is("{"))
            {
                depth++;
            }
            else if (tokens.Is("}") && --depth == 0)
            {
                return;
            }
        }

        throw new InvalidDataException($"Unterminated exploder block in '{path}'.");
    }

    private static void ReadPoint(SourceTokens tokens, string path)
    {
        for (int i = 0; i < 3; i++)
        {
            if (!tokens.MoveNext() || !double.TryParse(tokens.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
            {
                throw new InvalidDataException($"Invalid brush point in '{path}' at line {tokens.Line}.");
            }
        }

        if (!tokens.MoveNext() || !tokens.Is(")"))
        {
            throw new InvalidDataException($"Unterminated brush point in '{path}' at line {tokens.Line}.");
        }
    }

    private static string ReadMaterial(SourceTokens tokens, string path)
    {
        if (!tokens.MoveNext() || tokens.Is("}") || tokens.Is("{") || tokens.Is("(") || tokens.Is(")"))
        {
            throw new InvalidDataException($"Missing collision material in '{path}' at line {tokens.Line}.");
        }

        return tokens.Value;
    }
}
