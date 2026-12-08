using System.Diagnostics;
using MailClassifier.Web.Models;
using static MailClassifier.Web.Localization.AppText;

namespace MailClassifier.Web.Services;

/// <summary>
/// Drives one classification: it validates the email and the rules locally, calls the Kev client at
/// most once and wraps the answer or the typed error into a <see cref="ClassificationOutcome"/>.
/// A failed or cancelled attempt never produces a fabricated classification.
/// </summary>
public sealed class ClassificationService
{
    private readonly IKevClient _kevClient;

    public ClassificationService(IKevClient kevClient)
    {
        ArgumentNullException.ThrowIfNull(kevClient);
        _kevClient = kevClient;
    }

    /// <summary>
    /// Classifies one email against the given rules snapshot. Validation runs first, so an empty
    /// body or unusable rules are rejected without any HTTP call. The cancellation token is handed
    /// straight to the client, keeping cancellation cooperative.
    /// </summary>
    /// <param name="subject">Email subject; may be empty.</param>
    /// <param name="body">Email body; must be non-empty after trimming.</param>
    /// <param name="rules">The rules snapshot to classify with.</param>
    /// <param name="cancellationToken">Token cancelled when the user abandons the request.</param>
    public async Task<ClassificationOutcome> ClassifyAsync(
        string? subject,
        string? body,
        ClassificationRules rules,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(rules);

        var normalizedSubject = subject?.Trim() ?? string.Empty;
        var normalizedBody = body?.Trim() ?? string.Empty;

        if (Validate(normalizedBody, rules) is { } validationError)
        {
            return ClassificationOutcome.Failure(
                validationError,
                new KevDiagnostics(),
                rules,
                totalElapsedMs: 0);
        }

        var stopwatch = Stopwatch.StartNew();
        var result = await _kevClient
            .ClassifyAsync(normalizedSubject, normalizedBody, rules, cancellationToken)
            .ConfigureAwait(false);
        stopwatch.Stop();

        var elapsedMs = stopwatch.Elapsed.TotalMilliseconds;

        return result.IsSuccess && result.Value is { } classification
            ? ClassificationOutcome.Success(classification, result.Diagnostics, rules, elapsedMs)
            : ClassificationOutcome.Failure(
                result.Error ?? UnknownFailure(),
                result.Diagnostics,
                rules,
                elapsedMs);
    }

    /// <summary>
    /// Local validation of the email and the rules. Returns null when the call may be sent.
    /// </summary>
    private static KevError? Validate(string trimmedBody, ClassificationRules rules)
    {
        if (trimmedBody.Length == 0)
        {
            return new KevError(
                KevErrorKind.InvalidRequest,
                "The email body is empty; nothing was sent to Kev.",
                Text("The email body is required. Paste an email and try again."));
        }

        var ruleErrors = rules.Validate();
        if (ruleErrors.Count > 0)
        {
            return new KevError(
                KevErrorKind.InvalidRequest,
                $"The classification rules are not usable: {ruleErrors.Count} validation error(s).",
                Text("The classification rules are invalid. {0}", string.Join(" ", ruleErrors)));
        }

        return null;
    }

    /// <summary>
    /// Defensive fallback for a client that reports failure without an error. It is still a
    /// failure, never a substitute classification.
    /// </summary>
    private static KevError UnknownFailure() => new(
        KevErrorKind.MalformedResponse,
        "The Kev client reported a failure without an error value.",
        Text("Could not read the model response. Try again."));
}
