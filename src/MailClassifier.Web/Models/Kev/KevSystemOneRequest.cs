using System.Text.Json.Serialization;

namespace MailClassifier.Web.Models.Kev;

/// <summary>
/// Body of POST /v1/systemone. Verified against kev/api.py (SystemOneRequest) on 2026-09-23:
/// "state" is JSONContent, so an object is valid; "model" is a plain string; "questions" is a
/// non-empty dictionary of question id to question.
/// </summary>
internal sealed class KevSystemOneRequest
{
    [JsonPropertyName("model")]
    public string Model { get; init; } = string.Empty;

    [JsonPropertyName("state")]
    public KevEmailState State { get; init; } = new();

    [JsonPropertyName("questions")]
    public Dictionary<string, KevChoiceQuestion> Questions { get; init; } = [];
}

/// <summary>
/// The classified email as a JSON object. Kev flattens an object state into labelled text, so the
/// member names are what the model sees as labels.
/// </summary>
internal sealed class KevEmailState
{
    [JsonPropertyName("subject")]
    public string Subject { get; init; } = string.Empty;

    [JsonPropertyName("body")]
    public string Body { get; init; } = string.Empty;
}

/// <summary>
/// A "choice" question. kev/api.py requires 1..255 criteria entries of option name to description.
/// Every question is answered in the same forward pass and cannot see another question's answer,
/// so the instructions must be complete on their own.
/// </summary>
internal sealed class KevChoiceQuestion
{
    [JsonPropertyName("type")]
    public string Type { get; init; } = "choice";

    [JsonPropertyName("instructions")]
    public string Instructions { get; init; } = string.Empty;

    [JsonPropertyName("criteria")]
    public Dictionary<string, string> Criteria { get; init; } = [];
}
