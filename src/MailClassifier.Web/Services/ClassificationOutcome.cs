using MailClassifier.Web.Models;
using static MailClassifier.Web.Localization.AppText;

namespace MailClassifier.Web.Services;

/// <summary>
/// The view model of one classification attempt. It carries either the model's answer or a typed
/// error, always with the message for the user, the diagnostics payloads of the attempt and
/// the exact rules snapshot that was used, so technical identifiers can be resolved to the display
/// names that were in force for that answer.
/// </summary>
public sealed class ClassificationOutcome
{
    private ClassificationOutcome(
        ClassificationResult? result,
        KevError? error,
        string userMessage,
        KevDiagnostics diagnostics,
        ClassificationRules rules,
        double totalElapsedMs)
    {
        Result = result;
        Error = error;
        UserMessage = userMessage;
        Diagnostics = diagnostics;
        Rules = rules;
        TotalElapsedMs = totalElapsedMs;
    }

    /// <summary>True only when <see cref=Text("Result")/> holds an answer produced by the model.</summary>
    public bool IsSuccess => Result is not null;

    /// <summary>The model's answer, or null when the attempt failed.</summary>
    public ClassificationResult? Result { get; }

    /// <summary>The typed error, or null when the attempt succeeded.</summary>
    public KevError? Error { get; }

    /// <summary>message shown to the user for this outcome.</summary>
    public string UserMessage { get; }

    /// <summary>
    /// Request and response payloads of the attempt for the diagnostics panel. Never contains HTTP
    /// headers, so the optional API key cannot reach the user interface.
    /// </summary>
    public KevDiagnostics Diagnostics { get; }

    /// <summary>
    /// The rules snapshot used for this attempt. Presentation resolves identifiers against it so a
    /// later rules edit cannot relabel an answer that was produced under different texts.
    /// </summary>
    public ClassificationRules Rules { get; }

    /// <summary>Total round trip measured by this application, in milliseconds.</summary>
    public double TotalElapsedMs { get; }

    public static ClassificationOutcome Success(
        ClassificationResult result,
        KevDiagnostics diagnostics,
        ClassificationRules rules,
        double totalElapsedMs) =>
        new(result, null, Text("Classification complete."), diagnostics, rules, totalElapsedMs);

    public static ClassificationOutcome Failure(
        KevError error,
        KevDiagnostics diagnostics,
        ClassificationRules rules,
        double totalElapsedMs) =>
        new(null, error, error.UserMessage, diagnostics, rules, totalElapsedMs);
}
