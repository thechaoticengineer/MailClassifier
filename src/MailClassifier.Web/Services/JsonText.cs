using System.Text.Encodings.Web;
using System.Text.Json;
using static MailClassifier.Web.Localization.AppText;

namespace MailClassifier.Web.Services;

/// <summary>
/// Formats the payloads shown in the diagnostics panel. Only parseable JSON is re-indented; any
/// other body is returned unchanged apart from a length cap, so the panel never claims a shape the
/// server did not send. The result is always plain text: it is rendered through ordinary Razor text
/// nodes, which HTML-encode it, and it is never turned into markup.
/// </summary>
public static class JsonText
{
    /// <summary>Upper bound of the formatted text handed to the user interface.</summary>
    public const int MaxFormattedLength = 64 * 1024;

    /// <summary>Marker appended when the formatted text had to be cut off.</summary>
    public static string TruncationMarker => "\n" + Text("… (truncated)");

    private static readonly JsonSerializerOptions PrettyOptions = new()
    {
        WriteIndented = true,

        // The relaxed encoder keeps non-ASCII letters and characters such as '<' readable instead of
        // escaping them. This is safe because the text is rendered as text, never as HTML.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>
    /// Pretty-prints <paramref name="raw"/> when it is valid JSON and returns the bounded raw text
    /// otherwise. A null, empty or whitespace-only input yields an empty string.
    /// </summary>
    public static string Format(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        try
        {
            using var document = JsonDocument.Parse(raw);
            return Cap(JsonSerializer.Serialize(document.RootElement, PrettyOptions));
        }
        catch (JsonException)
        {
            // A truncated or malformed body is still worth showing exactly as it arrived.
            return Cap(raw);
        }
    }

    private static string Cap(string text) =>
        text.Length <= MaxFormattedLength
            ? text
            : string.Concat(text.AsSpan(0, MaxFormattedLength), TruncationMarker);
}
