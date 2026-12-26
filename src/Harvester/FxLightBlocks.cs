using Harvester.Gdt;

namespace Harvester;

internal static class FxLightBlocks
{
    private static readonly HashSet<string> Operators = ["+=", "-=", "*=", "/=", "&=", "|=", "++", "--", "&&", "||", "<=", ">=", "==", "!=", "<<", ">>"];

    public static IEnumerable<FxLightBlock> Read(SourceTokens tokens, string path)
    {
        if (!tokens.MoveNext())
        {
            throw UnexpectedToken(tokens, path);
        }

        if (tokens.Is(";"))
        {
            yield break;
        }

        Expect(tokens, path, "{");
        while (tokens.MoveNext() && !tokens.Is("}"))
        {
            string name = tokens.Value;
            ReadExpected(tokens, path, "{");
            var fields = new OrderedDictionary<string, string>(StringComparer.Ordinal);
            bool more = tokens.MoveNext();
            while (more && !tokens.Is("}"))
            {
                string key = tokens.Value;
                int line = tokens.Line;
                var values = new List<string>();
                while ((more = tokens.MoveNext()) && tokens.Line == line && !tokens.Is("}"))
                {
                    if (tokens.Quoted)
                    {
                        values.Add(tokens.Value.Replace("\\\"", "\"").Replace("\\\\", "\\"));
                    }
                    else
                    {
                        AppendValueTokens(tokens.Value, values);
                    }
                }

                fields[key] = string.Join(' ', values);
            }

            Expect(tokens, path, "}");
            ReadExpected(tokens, path, ";");
            yield return new FxLightBlock(name, fields);
        }

        Expect(tokens, path, "}");
        ReadExpected(tokens, path, ";");
    }

    private static void AppendValueTokens(string value, List<string> tokens)
    {
        int position = 0;
        while (position < value.Length)
        {
            int start = position++;
            char current = value[start];
            char next = position < value.Length ? value[position] : '\0';
            if (char.IsAsciiDigit(current) || (current is '-' or '.' && char.IsAsciiDigit(next)))
            {
                while (position < value.Length && (char.IsAsciiDigit(value[position]) || value[position] == '.'))
                {
                    position++;
                }

                if (position < value.Length && value[position] is 'e' or 'E')
                {
                    position++;
                    if (position < value.Length && value[position] is '+' or '-')
                    {
                        position++;
                    }

                    while (position < value.Length && char.IsAsciiDigit(value[position]))
                    {
                        position++;
                    }
                }
            }
            else if (char.IsAsciiLetter(current) || current is '_' or '/' or '\\')
            {
                while (position < value.Length && (char.IsAsciiLetterOrDigit(value[position]) || value[position] == '_'))
                {
                    position++;
                }
            }
            else if (position < value.Length && Operators.Contains(value[start..(position + 1)]))
            {
                position++;
            }

            tokens.Add(value[start..position]);
        }
    }

    private static void ReadExpected(SourceTokens tokens, string path, string value)
    {
        if (!tokens.MoveNext())
        {
            throw UnexpectedToken(tokens, path);
        }

        Expect(tokens, path, value);
    }

    private static void Expect(SourceTokens tokens, string path, string value)
    {
        if (!tokens.Is(value))
        {
            throw UnexpectedToken(tokens, path);
        }
    }

    private static InvalidDataException UnexpectedToken(SourceTokens tokens, string path)
    {
        return new InvalidDataException($"Invalid dynamic light in '{path}' at line {tokens.Line}.");
    }
}
