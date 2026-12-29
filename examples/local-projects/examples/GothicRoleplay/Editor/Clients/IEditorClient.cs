using System.Text.Json.Nodes;

namespace GothicRoleplay.Editor.Clients;

/// <summary>A page of the tree editor: in the game (CEF) or in the web panel.</summary>
public interface IEditorClient
{
    string Name { get; }
    /// <summary>The player with the editor open; null: a browser outside the game.</summary>
    Player? Player { get; }
    void Send(string name, JsonNode payload);
}
