using System.Text.Json.Nodes;

namespace GothicRoleplay.Editor.Clients;

/// <summary>The editor in the game. Messages above the CEF limit go in "bte.part" pieces, which the page joins.</summary>
public sealed class PlayerEditorClient(Server server, Player player) : IEditorClient
{
    private const int PartBudget = 14000;
    private int sequence;

    public Player? Player => player;

    public string Name
    {
        get
        {
            try
            {
                return player.Name;
            }
            catch (Exception error) when (error is ObjectDisposedException or GothicApiException)
            {
                return Tr("player");
            }
        }
    }

    public void Send(string name, JsonNode payload)
    {
        string text = payload.ToJsonString(EditorDocs.Relaxed);
        if (text.Sum(Cost) <= PartBudget)
        {
            server.Cef.Send(player, name, payload);
            return;
        }

        List<string> parts = Split(text);
        int message = ++sequence;
        for (int i = 0; i < parts.Count; i++)
        {
            server.Cef.Send(player, "bte.part", new JsonObject { ["s"] = message, ["i"] = i, ["n"] = parts.Count, ["name"] = name, ["d"] = parts[i] });
        }
    }

    private static List<string> Split(string text)
    {
        var parts = new List<string>();
        int start = 0;
        int cost = 0;
        for (int i = 0; i < text.Length; i++)
        {
            int next = Cost(text[i]);
            if (cost + next > PartBudget && i > start && !char.IsLowSurrogate(text[i]))
            {
                parts.Add(text[start..i]);
                start = i;
                cost = 0;
            }

            cost += next;
        }

        parts.Add(text[start..]);
        return parts;
    }

    /// <summary>
    /// Length of a character in the CEF envelope: the text of a piece is the field "d", which the SDK encodes with the
    /// default JSON encoder (Unicode and HTML characters, the quote too, as \uXXXX, a backslash as \\).
    /// </summary>
    private static int Cost(char sign) => sign switch
    {
        '\\' => 2,
        '"' or < ' ' or > '~' or '<' or '>' or '&' or '\'' or '+' or '`' => 6,
        _ => 1,
    };
}
