namespace GothicRoleplay.Panel.Content;

/// <summary>A value in a JSON text: from which to which character, and what it holds.</summary>
internal sealed class JsonSpan
{
    public int Start { get; init; }
    public int End { get; set; }
    public bool IsObject { get; init; }
    public bool IsArray { get; init; }
    public List<JsonMember> Members { get; } = [];
}

/// <summary>A field of an object or an element of a list. Comma: the place of the comma after it (-1: none).</summary>
internal sealed class JsonMember(string name, int start, JsonSpan value)
{
    public string Name { get; } = name;
    public int Start { get; } = start;
    public JsonSpan Value { get; } = value;
    public int Comma { get; set; } = -1;
}

/// <summary>Reads where values lie in valid JSON with comments and trailing commas.</summary>
internal sealed class JsonSpanReader(string text)
{
    private int at;

    public static JsonSpan Read(string text) => new JsonSpanReader(text).Value();

    private JsonSpan Value()
    {
        SkipBlank();
        int start = at;
        char first = text[at];
        if (first is '{' or '[')
        {
            return Container(start, first == '{');
        }

        if (first == '"')
        {
            Quoted();
        }
        else
        {
            while (at < text.Length && text[at] is not (',' or '}' or ']' or '/') && !char.IsWhiteSpace(text[at]))
            {
                at++;
            }
        }

        return new JsonSpan { Start = start, End = at };
    }

    private JsonSpan Container(int start, bool isObject)
    {
        var container = new JsonSpan { Start = start, IsObject = isObject, IsArray = !isObject };
        at++;
        SkipBlank();
        while (text[at] is not ('}' or ']'))
        {
            int memberStart = at;
            string name = "";
            if (isObject)
            {
                name = System.Text.Json.JsonSerializer.Deserialize<string>(Quoted())!;
                SkipBlank();
                at++;
            }

            var member = new JsonMember(name, memberStart, Value());
            container.Members.Add(member);
            SkipBlank();
            if (text[at] == ',')
            {
                member.Comma = at++;
                SkipBlank();
            }
        }

        container.End = ++at;
        return container;
    }

    private string Quoted()
    {
        int start = at++;
        while (text[at] != '"')
        {
            at += text[at] == '\\' ? 2 : 1;
        }

        return text[start..++at];
    }

    private void SkipBlank()
    {
        while (at < text.Length)
        {
            if (char.IsWhiteSpace(text[at]) || text[at] == '\uFEFF')
            {
                at++;
            }
            else if (text.AsSpan(at).StartsWith("//"))
            {
                int line = text.IndexOf('\n', at);
                at = line < 0 ? text.Length : line;
            }
            else if (text.AsSpan(at).StartsWith("/*"))
            {
                at = text.IndexOf("*/", at + 2, StringComparison.Ordinal) + 2;
            }
            else
            {
                return;
            }
        }
    }
}
