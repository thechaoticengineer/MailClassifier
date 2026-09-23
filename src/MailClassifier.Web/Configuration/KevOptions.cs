namespace MailClassifier.Web.Configuration;

/// <summary>
/// Configuration of the local Kev server, bound from the "Kev" section.
/// The optional API key is a secret: it is never logged, never serialised into a DTO and never
/// copied into the diagnostics data shown in the user interface.
/// </summary>
public sealed class KevOptions
{
    public const string SectionName = "Kev";

    /// <summary>
    /// Name of the configuration key that carries the API key the way Kev documents it.
    /// The default host configuration reads environment variables without a prefix, so the
    /// environment variable KEV_API_KEY arrives under exactly this key.
    /// </summary>
    public const string ApiKeyEnvironmentVariable = "KEV_API_KEY";

    /// <summary>Base address of the Kev HTTP server.</summary>
    public string BaseAddress { get; set; } = "http://127.0.0.1:8009";

    /// <summary>Model name sent in every request; "kev-latest" is the server's own default.</summary>
    public string Model { get; set; } = "kev-latest";

    /// <summary>HTTP timeout for a single call, in seconds.</summary>
    public int TimeoutSeconds { get; set; } = 120;

    /// <summary>
    /// Optional API key. Kev only requires it when the server was started with KEV_API_KEY set,
    /// and then expects "Authorization: Bearer &lt;key&gt;" on every /v1/* call.
    /// </summary>
    public string? ApiKey { get; set; }

    /// <summary>
    /// The base address as an absolute URI with a trailing slash, so relative request paths
    /// combine correctly. Returns null when <see cref="BaseAddress"/> cannot be used.
    /// </summary>
    public Uri? TryGetBaseUri()
    {
        if (string.IsNullOrWhiteSpace(BaseAddress))
        {
            return null;
        }

        var text = BaseAddress.Trim();
        if (!text.EndsWith('/'))
        {
            text += "/";
        }

        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri))
        {
            return null;
        }

        return uri.Scheme is "http" or "https" ? uri : null;
    }

    /// <summary>
    /// Returns the configuration problems in English; these are developer facing and are reported
    /// at application start. An empty list means the typed client can be configured.
    /// </summary>
    public IReadOnlyList<string> GetValidationErrors()
    {
        var errors = new List<string>();

        if (TryGetBaseUri() is null)
        {
            errors.Add($"{SectionName}:{nameof(BaseAddress)} must be an absolute http or https URL.");
        }

        if (string.IsNullOrWhiteSpace(Model))
        {
            errors.Add($"{SectionName}:{nameof(Model)} must not be empty.");
        }

        if (TimeoutSeconds is < 1 or > 3600)
        {
            errors.Add($"{SectionName}:{nameof(TimeoutSeconds)} must be between 1 and 3600.");
        }

        return errors;
    }
}
