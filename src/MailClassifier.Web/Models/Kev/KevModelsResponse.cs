using System.Text.Json.Serialization;

namespace MailClassifier.Web.Models.Kev;

/// <summary>
/// Response of GET /v1/models: one model card per accepted model name. Only the name is used;
/// the serving details the card also carries are ignored.
/// </summary>
internal sealed class KevModelsResponse
{
    [JsonPropertyName("models")]
    public List<KevModelCard>? Models { get; init; }
}

internal sealed class KevModelCard
{
    [JsonPropertyName("name")]
    public string? Name { get; init; }
}
