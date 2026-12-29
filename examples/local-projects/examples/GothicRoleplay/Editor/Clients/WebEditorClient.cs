using System.Text.Json.Nodes;
using System.Threading.Channels;

namespace GothicRoleplay.Editor.Clients;

/// <summary>The editor in the web panel. Messages wait here until the page asks for them.</summary>
public sealed class WebEditorClient : IEditorClient
{
    /// <summary>Whoever does not collect loses the oldest: the live view sends new ones anyway.</summary>
    private const int MostWaiting = 200;
    private const int MostAtOnce = 50;

    private readonly Channel<JsonObject> waiting =
        Channel.CreateBounded<JsonObject>(new BoundedChannelOptions(MostWaiting) { FullMode = BoundedChannelFullMode.DropOldest });

    public string Name => "panel WWW";
    public Player? Player => null;

    /// <summary>The server keeps its trees and catalogues, so every message is a copy.</summary>
    public void Send(string name, JsonNode payload) =>
        waiting.Writer.TryWrite(new JsonObject { ["name"] = name, ["payload"] = payload.DeepClone() });

    /// <summary>Messages since the last question; empty when nothing came in the given time.</summary>
    public async Task<IReadOnlyList<JsonObject>> Receive(TimeSpan patience, CancellationToken cancellation)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        limit.CancelAfter(patience);
        var messages = new List<JsonObject>();
        try
        {
            await waiting.Reader.WaitToReadAsync(limit.Token).ConfigureAwait(false);
            while (messages.Count < MostAtOnce && waiting.Reader.TryRead(out JsonObject? message))
            {
                messages.Add(message);
            }
        }
        catch (OperationCanceledException)
        {
            // Nothing new; the page asks again.
        }

        return messages;
    }
}
