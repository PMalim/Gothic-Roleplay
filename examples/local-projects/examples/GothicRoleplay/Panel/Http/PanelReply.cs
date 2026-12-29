using System.IO.Compression;
using System.Net;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace GothicRoleplay.Panel.Http;

/// <summary>An HTTP answer: protective headers, JSON and files, compressed.</summary>
internal sealed class PanelReply(HttpListenerContext context)
{
    private const int CompressFrom = 1024;
    private static readonly JsonDocumentOptions Deep = new() { MaxDepth = 256 };
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        MaxDepth = 256,
    };

    private readonly HttpListenerResponse response = context.Response;

    public void Protect()
    {
        response.Headers["X-Content-Type-Options"] = "nosniff";
        // The tree editor is a frame of this very page.
        response.Headers["X-Frame-Options"] = "SAMEORIGIN";
        response.Headers["Referrer-Policy"] = "no-referrer";
        response.Headers["Content-Security-Policy"] =
            "default-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; frame-ancestors 'self'; base-uri 'none'; form-action 'self'";
    }

    public void SetCookie(string name, string value, TimeSpan age, bool isSecure) =>
        response.Headers["Set-Cookie"] =
            $"{name}={value}; Path=/; HttpOnly; SameSite=Strict; Max-Age={(int)age.TotalSeconds}{(isSecure ? "; Secure" : "")}";

    /// <summary>
    /// Reads everything out of the value at once. A sheet with lists that are read from the game later
    /// would otherwise ask the game from the HTTP thread, which is not allowed.
    /// </summary>
    public static JsonElement Freeze(object value) => JsonSerializer.SerializeToElement(value, value.GetType(), Options);

    public Task Json(int status, object value)
    {
        response.StatusCode = status;
        return File(new PanelFile(JsonSerializer.SerializeToUtf8Bytes(value, value.GetType(), Options), "application/json; charset=utf-8"), "no-store");
    }

    public async Task File(PanelFile file, string cache)
    {
        response.ContentType = file.Type;
        response.Headers["Cache-Control"] = cache;
        byte[] content = file.Content;
        bool isPicture = file.Type == "image/png";
        if (!isPicture && content.Length >= CompressFrom && (context.Request.Headers["Accept-Encoding"] ?? "").Contains("gzip", StringComparison.OrdinalIgnoreCase))
        {
            content = Compress(content);
            response.Headers["Content-Encoding"] = "gzip";
        }

        response.ContentLength64 = content.Length;
        await response.OutputStream.WriteAsync(content).ConfigureAwait(false);
    }

    public async Task TryJson(int status, object value)
    {
        try
        {
            await Json(status, value).ConfigureAwait(false);
        }
        catch (Exception error) when (error is HttpListenerException or InvalidOperationException or IOException)
        {
            // The browser has gone or the answer has already started.
        }
    }

    public void Close()
    {
        try
        {
            response.Close();
        }
        catch (Exception error) when (error is HttpListenerException or InvalidOperationException or IOException)
        {
            // The browser has gone.
        }
    }

    public static async Task<JsonElement> ReadJson(HttpListenerRequest request, int limit)
    {
        var content = new MemoryStream();
        var buffer = new byte[16 * 1024];
        int read;
        while ((read = await request.InputStream.ReadAsync(buffer).ConfigureAwait(false)) > 0)
        {
            content.Write(buffer, 0, read);
            if (content.Length > limit)
            {
                throw new PanelException(Tr("The request is too large."), 413);
            }
        }

        if (content.Length == 0)
        {
            return default;
        }

        using JsonDocument document = JsonDocument.Parse(content.ToArray(), Deep);
        return document.RootElement.Clone();
    }

    private static byte[] Compress(byte[] content)
    {
        using var result = new MemoryStream();
        using (var gzip = new GZipStream(result, CompressionLevel.Fastest))
        {
            gzip.Write(content);
        }

        return result.ToArray();
    }
}
