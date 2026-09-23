using MailClassifier.Web.Models;

namespace MailClassifier.Web.Services;

/// <summary>
/// One recorded Kev call, shown by the diagnostics panel. It carries only data the Kev client
/// already exposes: the endpoint, the exact request body, the bounded response body and the
/// reported numbers. HTTP headers are deliberately absent from <see cref="KevDiagnostics"/>, so the
/// optional API key cannot reach the user interface through this record either.
/// </summary>
public sealed record KevCallRecord
{
    /// <summary>Polish label of the operation, for example "Klasyfikacja wiadomości".</summary>
    public required string OperationLabel { get; init; }

    /// <summary>True when the call produced a usable answer.</summary>
    public required bool IsSuccess { get; init; }

    /// <summary>Polish one-line outcome shown next to the payloads.</summary>
    public required string StatusText { get; init; }

    /// <summary>Request and response payloads of the attempt.</summary>
    public required KevDiagnostics Diagnostics { get; init; }

    /// <summary>Token usage reported by the server, when the answer carried it.</summary>
    public ClassificationUsage? Usage { get; init; }

    /// <summary>Server side "latency_ms", when the answer carried it.</summary>
    public double? ServerLatencyMs { get; init; }
}

/// <summary>
/// Keeps the most recent Kev call of the current Blazor circuit so the diagnostics panel can show
/// what really happened, for successful and failed calls alike. It is registered per circuit, so
/// the payloads of one session never appear in another.
/// </summary>
public sealed class KevCallLog
{
    /// <summary>The most recent recorded call, or null when none was made yet.</summary>
    public KevCallRecord? Last { get; private set; }

    /// <summary>Raised after <see cref="Last"/> has been replaced.</summary>
    public event Action? Changed;

    /// <summary>Records a call that actually reached the transport.</summary>
    public void Record(KevCallRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        Last = record;
        Changed?.Invoke();
    }
}
