using System.Collections.Specialized;
using System.Text.Json;

namespace GothicRoleplay.Panel.Http;

/// <summary>A problem to show on the page, with an HTTP code.</summary>
internal sealed class PanelException(string message, int status = 400) : Exception(message)
{
    public int Status { get; } = status;
}

/// <summary>Ready bytes instead of JSON, e.g. the picture of the map.</summary>
internal sealed record PanelFile(byte[] Content, string Type);

/// <summary>A request after signing in: parameters of the address and a JSON body.</summary>
internal sealed class PanelRequest(NameValueCollection query, JsonElement body, string address, CancellationToken stopping)
{
    public string Address { get; } = address;
    public CancellationToken Stopping { get; } = stopping;

    public string Query(string name) => query[name] ?? "";

    public float QueryNumber(string name) =>
        float.TryParse(query[name], System.Globalization.CultureInfo.InvariantCulture, out float value) && float.IsFinite(value)
            ? value
            : throw new PanelException(Tr($"The number '{name}' is missing."));

    public long QueryWhole(string name) =>
        long.TryParse(query[name], System.Globalization.CultureInfo.InvariantCulture, out long value)
            ? value
            : throw new PanelException(Tr($"The number '{name}' is missing."));

    public string Text(string name) => Find(name) is { ValueKind: JsonValueKind.String } value ? value.GetString()! : "";

    public string DemandText(string name) => Text(name) is { Length: > 0 } text ? text : throw new PanelException(Tr($"The field '{name}' is missing."));

    public bool Flag(string name) => Find(name) is { ValueKind: JsonValueKind.True };

    public int Number(string name) => (int)Math.Clamp(Real(name), int.MinValue, int.MaxValue);

    public float Real(string name) =>
        Find(name) is { ValueKind: JsonValueKind.Number } value && value.TryGetSingle(out float number) && float.IsFinite(number)
            ? number
            : throw new PanelException(Tr($"The number '{name}' is missing."));

    public bool Has(string name) => Find(name) is { ValueKind: not JsonValueKind.Null };

    public JsonElement Demand(string name) => Find(name) ?? throw new PanelException(Tr($"The field '{name}' is missing."));

    private JsonElement? Find(string name) =>
        body.ValueKind == JsonValueKind.Object && body.TryGetProperty(name, out JsonElement value) ? value : null;
}

/// <summary>Addresses of the API: method and path → handler.</summary>
internal sealed class PanelRoutes
{
    private readonly Dictionary<(string Method, string Path), Func<PanelRequest, Task<object?>>> handlers = [];

    public void Get(string path, Func<PanelRequest, Task<object?>> handler) => handlers.Add(("GET", path), handler);

    public void Post(string path, Func<PanelRequest, Task<object?>> handler) => handlers.Add(("POST", path), handler);

    public Func<PanelRequest, Task<object?>>? Find(string method, string path) => handlers.GetValueOrDefault((method, path));
}
