namespace MailClassifier.Web.Models;

/// <summary>
/// A validated classification produced by the model. Every value here comes from the Kev answer;
/// the client never substitutes a fabricated classification.
/// </summary>
public sealed class ClassificationResult
{
    /// <summary>Winning category, always one of the canonical category identifiers.</summary>
    public required string CategoryId { get; init; }

    /// <summary>Winning urgency level, always one of the canonical urgency identifiers.</summary>
    public required string UrgencyId { get; init; }

    /// <summary>
    /// Category probabilities, highest first. Empty when the server reported none; the user
    /// interface then hides the bars instead of showing invented values.
    /// </summary>
    public IReadOnlyList<OptionProbability> CategoryProbabilities { get; init; } = [];

    /// <summary>Urgency probabilities, highest first. Empty when the server reported none.</summary>
    public IReadOnlyList<OptionProbability> UrgencyProbabilities { get; init; } = [];

    /// <summary>
    /// The model's self-reported confidence for the mail type question, as returned by Kev.
    /// It is not a measured accuracy rate and must never be presented as one.
    /// Null when the server did not report it.
    /// </summary>
    public double? CategoryConfidence { get; init; }

    /// <summary>
    /// The model's self-reported confidence for the urgency question, as returned by Kev.
    /// It is not a measured accuracy rate and must never be presented as one.
    /// Null when the server did not report it.
    /// </summary>
    public double? UrgencyConfidence { get; init; }

    /// <summary>Model name echoed by the server, when present.</summary>
    public string? ModelName { get; init; }

    /// <summary>Token usage reported by the server, when present.</summary>
    public ClassificationUsage? Usage { get; init; }

    /// <summary>Server side latency in milliseconds, as reported in "latency_ms".</summary>
    public double? LatencyMs { get; init; }
}

/// <summary>One option and the probability the model assigned to it.</summary>
/// <param name="OptionId">Canonical category or urgency identifier.</param>
/// <param name="Probability">Probability in the range 0..1 as reported by the model.</param>
public sealed record OptionProbability(string OptionId, double Probability);

/// <summary>Token counts reported by the server. Output tokens count the serialised answers.</summary>
public sealed record ClassificationUsage(int InputTokens, int OutputTokens);
