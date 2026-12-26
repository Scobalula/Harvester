using System.Security.Cryptography;
using System.Text;

namespace Harvester.Gdt;

internal sealed record GdtDefinition(string Name, string Target, bool Derived, int Start, int End, string Fingerprint)
{
    public static IEnumerable<GdtDefinition> Parse(string text, string path)
    {
        var tokens = new SourceTokens(text, "{}[]()");
        if (!tokens.MoveNext() || !tokens.Is("{"))
        {
            throw new InvalidDataException($"Expected opening brace in {path}.");
        }

        var body = new StringBuilder();
        while (tokens.MoveNext())
        {
            if (tokens.Is("}") && !tokens.MoveNext())
            {
                yield break;
            }

            int start = tokens.Line;
            string name = tokens.Value;
            if (!tokens.Quoted || !tokens.MoveNext() || !(tokens.Is("(") || tokens.Is("[")))
            {
                throw new InvalidDataException($"Invalid declaration at {path}:{start}.");
            }

            bool derived = tokens.Is("[");
            string target = ReadString(tokens, path);
            if (!tokens.MoveNext() || !tokens.Is(derived ? "]" : ")") || !tokens.MoveNext() || !tokens.Is("{"))
            {
                throw new InvalidDataException($"Invalid header at {path}:{start}.");
            }

            body.Clear().Append(derived).Append(target.Length).Append(':').Append(target);
            while (tokens.MoveNext() && !tokens.Is("}"))
            {
                if (tokens.Is("{"))
                {
                    throw new InvalidDataException($"Unexpected opening brace at {path}:{tokens.Line}.");
                }

                body.Append(tokens.Quoted ? 'q' : 't').Append(tokens.Value.Length).Append(':').Append(tokens.Value);
            }

            if (!tokens.Is("}"))
            {
                throw new InvalidDataException($"Unclosed definition at {path}:{start}.");
            }

            string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(body.ToString())));
            yield return new GdtDefinition(name, target, derived, start, tokens.Line, hash);
        }

        throw new InvalidDataException($"Missing closing brace in {path}.");
    }

    private static string ReadString(SourceTokens tokens, string path)
    {
        if (!tokens.MoveNext() || !tokens.Quoted)
        {
            throw new InvalidDataException($"Expected a string at {path}:{tokens.Line}.");
        }

        return tokens.Value;
    }
}
