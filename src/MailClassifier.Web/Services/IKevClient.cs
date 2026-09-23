using MailClassifier.Web.Models;

namespace MailClassifier.Web.Services;

/// <summary>
/// The only component that talks to the Kev server. It returns validated domain results and typed
/// errors; the wire shapes never leave this boundary.
/// </summary>
public interface IKevClient
{
    /// <summary>
    /// Classifies one email with a single POST /v1/systemone carrying both independent questions.
    /// Expected failures are returned as a typed error instead of an exception.
    /// </summary>
    /// <param name="subject">Email subject; may be empty.</param>
    /// <param name="body">Email body; must not be empty.</param>
    /// <param name="rules">The rules providing instructions and the option descriptions.</param>
    /// <param name="cancellationToken">Token used to distinguish a user cancellation from a timeout.</param>
    Task<KevResult<ClassificationResult>> ClassifyAsync(
        string subject,
        string body,
        ClassificationRules rules,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks that the server is reachable with GET /v1/models and reports the model names it
    /// returned, when the body could be parsed.
    /// </summary>
    Task<KevResult<KevConnectionInfo>> CheckConnectionAsync(CancellationToken cancellationToken = default);
}

/// <summary>Reachability report of the Kev server.</summary>
/// <param name="BaseAddress">The base address that answered.</param>
/// <param name="ConfiguredModel">The model name this application sends.</param>
/// <param name="AvailableModels">Model names reported by the server; empty when not parsable.</param>
public sealed record KevConnectionInfo(
    string BaseAddress,
    string ConfiguredModel,
    IReadOnlyList<string> AvailableModels);
