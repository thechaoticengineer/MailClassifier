using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MailClassifier.Web.Models.Kev;

/// <summary>
/// The single serializer configuration used for every Kev payload. All wire members carry an
/// explicit <see cref="JsonPropertyNameAttribute"/>, so no naming policy is applied here.
/// The relaxed encoder keeps non-ASCII characters readable in the request body and in the
/// diagnostics panel instead of escaping them to \uXXXX.
/// </summary>
public static class KevJson
{
    /// <summary>Shared options; also reused by the diagnostics panel to pretty print payloads.</summary>
    public static JsonSerializerOptions Options { get; } = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = true,
        PropertyNamingPolicy = null,
    };
}
