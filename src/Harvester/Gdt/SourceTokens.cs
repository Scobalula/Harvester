namespace Harvester.Gdt;

internal sealed class SourceTokens(string text, string punctuation, bool semicolonComments)
{
    private int _position;

    public int Line { get; private set; } = 1;
    public string Value { get; private set; } = string.Empty;
    public bool Quoted { get; private set; }

    public SourceTokens(string text, string punctuation) : this(text, punctuation, false)
    {
    }

    public bool Is(string token)
    {
        return !Quoted && Value == token;
    }

    public bool MoveNext()
    {
        while (_position < text.Length)
        {
            char current = text[_position];
            if (char.IsWhiteSpace(current))
            {
                Advance();
                continue;
            }

            if ((semicolonComments && current == ';') || (punctuation.Length > 0 && text.AsSpan(_position).StartsWith("//")))
            {
                while (_position < text.Length && text[_position] != '\n')
                {
                    Advance();
                }

                continue;
            }

            if (punctuation.Length > 0 && (text.AsSpan(_position).StartsWith("/*") || text.AsSpan(_position).StartsWith("/@")))
            {
                string end = text[_position + 1] + "/";
                _position += 2;
                while (_position < text.Length && !text.AsSpan(_position).StartsWith(end))
                {
                    Advance();
                }

                if (_position == text.Length)
                {
                    throw new InvalidDataException($"Unterminated comment at line {Line}.");
                }

                _position += 2;
                continue;
            }

            Quoted = current == '"';
            int start = _position++;
            if (Quoted)
            {
                while (_position < text.Length && text[_position] != '"')
                {
                    if (text[_position] == '\\' && _position + 1 < text.Length && text[_position + 1] is '\\' or '"')
                    {
                        _position++;
                    }

                    Advance();
                }

                if (_position == text.Length)
                {
                    throw new InvalidDataException($"Unterminated string at line {Line}.");
                }

                Value = text[(start + 1).._position++];
                return true;
            }

            if (!punctuation.Contains(current))
            {
                while (_position < text.Length && !char.IsWhiteSpace(text[_position]) && text[_position] != '"' && !punctuation.Contains(text[_position]))
                {
                    if (punctuation.Length > 0 && text[_position] == '/' && _position + 1 < text.Length && text[_position + 1] is '/' or '*' or '@')
                    {
                        break;
                    }

                    _position++;
                }
            }

            Value = text[start.._position];
            return true;
        }

        return false;
    }

    private void Advance()
    {
        if (text[_position++] == '\n')
        {
            Line++;
        }
    }
}
