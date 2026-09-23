using System.Text.Json.Serialization;

namespace MailClassifier.Web.Models.Kev;

/// <summary>
/// Response of POST /v1/systemone.
/// Deviation from the documented example, observed in kev/serve.py on 2026-09-23: the README
/// prints "latency_ms": 495 while the server produces round(seconds * 1000, 1), so the value can
/// carry a decimal part. It is therefore read as a floating point number, not an integer.
/// Every member is nullable on purpose: a missing member is a protocol problem that the client
/// reports as a malformed response rather than replacing with a fabricated value.
/// </summary>
internal sealed class KevSystemOneResponse
{
    [JsonPropertyName("model")]
    public string? Model { get; init; }

    [JsonPropertyName("answers")]
    public Dictionary<string, KevAnswer>? Answers { get; init; }

    [JsonPropertyName("usage")]
    public KevUsage? Usage { get; init; }

    [JsonPropertyName("latency_ms")]
    public double? LatencyMs { get; init; }
}

/// <summary>One answer. Only the "choice" members are used; this client asks choice questions only.</summary>
internal sealed class KevAnswer
{
    [JsonPropertyName("type")]
    public string? Type { get; init; }

    [JsonPropertyName("choice")]
    public string? Choice { get; init; }

    /// <summary>
    /// Probability per option name. Values are nullable so a null in the payload is ignored
    /// instead of failing the whole mapping.
    /// </summary>
    [JsonPropertyName("probabilities")]
    public Dictionary<string, double?>? Probabilities { get; init; }

    /// <summary>
    /// The model's self-reported confidence (p_max normalised over the option count).
    /// It is not a measured accuracy rate.
    /// </summary>
    [JsonPropertyName("confidence")]
    public double? Confidence { get; init; }
}

/// <summary>Token counts reported by the server; output tokens count the serialised answers.</summary>
internal sealed class KevUsage
{
    [JsonPropertyName("input_tokens")]
    public int? InputTokens { get; init; }

    [JsonPropertyName("output_tokens")]
    public int? OutputTokens { get; init; }
}
