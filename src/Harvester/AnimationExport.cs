using System.Globalization;
using CallOfFile;
using Harvester.Gdt;

namespace Harvester;

internal static class AnimationExport
{
    public static IReadOnlyList<AnimationKey>? Read(string path)
    {
        string extension = Path.GetExtension(path).ToLowerInvariant();
        if (extension is not (".xanim_bin" or ".xanim_export"))
        {
            return null;
        }

        using var reader = TokenReader.Create(path);
        reader.ReadToken<TokenData>("ANIMATION");
        if (reader.ReadToken<TokenDataUInt>("VERSION").Value > 4)
        {
            return null;
        }

        foreach (var token in reader.ReadTokens())
        {
            if (token.Token.Name == "NOTETRACKS")
            {
                return ReadTracks(reader, path);
            }

            if (token.Token.Name == "NUMKEYS")
            {
                return ReadKeys(reader, ((TokenDataUInt)token).Value);
            }
        }

        throw new InvalidDataException($"Missing notetrack section in '{path}'.");
    }

    public static IReadOnlyList<AnimationKey> ReadSidecar(string path)
    {
        var tokens = new SourceTokens(SourceText.Read(path), ",;", true);
        if (!MoveNext(tokens))
        {
            return [];
        }

        if (tokens.Is("FIRSTFRAME"))
        {
            ReadNumber(tokens, path);
            ReadExpected(tokens, "NUMFRAMES", path);
            ReadNumber(tokens, path);
            MoveNext(tokens);
        }

        if (!tokens.Is("NUMKEYS"))
        {
            throw new InvalidDataException($"Expected NUMKEYS in '{path}' at line {tokens.Line}.");
        }

        int count = ReadNumber(tokens, path);
        var keys = new List<AnimationKey>();
        for (int i = 0; i < count; i++)
        {
            ReadExpected(tokens, "FRAME", path);
            int frame = ReadNumber(tokens, path);
            if (!MoveNext(tokens))
            {
                throw new InvalidDataException($"Expected a notetrack name in '{path}' at line {tokens.Line}.");
            }

            keys.Add(new AnimationKey(frame, tokens.Value));
        }

        return keys;
    }

    private static IReadOnlyList<AnimationKey> ReadTracks(TokenReader reader, string path)
    {
        uint part = reader.ReadToken<TokenDataUInt>("PART").Value;
        if (part != 0)
        {
            throw new InvalidDataException($"Expected notetracks for part 0 in '{path}'.");
        }

        if (reader.ReadToken<TokenDataUInt>("NUMTRACKS").Value == 0)
        {
            return [];
        }

        if (reader.ReadToken<TokenDataUInt>("NOTETRACK").Value != 0)
        {
            throw new InvalidDataException($"Expected notetrack 0 in '{path}'.");
        }

        return ReadKeys(reader, reader.ReadToken<TokenDataUInt>("NUMKEYS").Value);
    }

    private static IReadOnlyList<AnimationKey> ReadKeys(TokenReader reader, uint count)
    {
        var keys = new List<AnimationKey>();
        for (uint i = 0; i < count; i++)
        {
            var key = reader.ReadToken<TokenDataUIntString>("FRAME");
            keys.Add(new AnimationKey(unchecked((int)key.IntegerValue), key.StringValue));
        }

        return keys;
    }

    private static bool MoveNext(SourceTokens tokens)
    {
        while (tokens.MoveNext())
        {
            if (!tokens.Is(","))
            {
                return true;
            }
        }

        return false;
    }

    private static void ReadExpected(SourceTokens tokens, string value, string path)
    {
        if (!MoveNext(tokens) || !tokens.Is(value))
        {
            throw new InvalidDataException($"Expected {value} in '{path}' at line {tokens.Line}.");
        }
    }

    private static int ReadNumber(SourceTokens tokens, string path)
    {
        if (!MoveNext(tokens) || tokens.Quoted || !int.TryParse(tokens.Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int number))
        {
            throw new InvalidDataException($"Expected a frame or key count in '{path}' at line {tokens.Line}.");
        }

        return number;
    }
}
