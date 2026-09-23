namespace MailClassifier.Web.Services;

/// <summary>The expected failure modes of a Kev call. None of them is reported as an exception.</summary>
public enum KevErrorKind
{
    /// <summary>The server could not be reached at all.</summary>
    NoConnection,

    /// <summary>The configured HTTP timeout elapsed before the server answered.</summary>
    Timeout,

    /// <summary>The caller cancelled the operation.</summary>
    Canceled,

    /// <summary>The server answered with a non-success status code.</summary>
    HttpError,

    /// <summary>The body could not be parsed, or it did not match the documented answer shape.</summary>
    MalformedResponse,

    /// <summary>The call was rejected locally because the email or the rules were not usable.</summary>
    InvalidRequest,
}

/// <summary>
/// A failed Kev call: the kind, an English technical detail for the diagnostics panel and a Polish
/// message for the user. Neither text ever contains the API key.
/// </summary>
/// <param name="Kind">The failure mode.</param>
/// <param name="TechnicalDetail">English detail for diagnostics and logs.</param>
/// <param name="UserMessage">Polish message shown in the user interface.</param>
public sealed record KevError(KevErrorKind Kind, string TechnicalDetail, string UserMessage);

/// <summary>
/// What the client can show about a call without revealing a secret: the endpoint, the exact
/// request body it sent and the raw response body it received, both truncated to a sane cap.
/// HTTP headers are deliberately not part of this type, so the Authorization header carrying the
/// API key can never reach the user interface.
/// </summary>
public sealed class KevDiagnostics
{
    /// <summary>Method and absolute URL of the call, for example "POST http://127.0.0.1:8009/v1/systemone".</summary>
    public string Endpoint { get; init; } = string.Empty;

    /// <summary>The exact JSON body that was sent, or null when nothing was sent.</summary>
    public string? RequestJson { get; init; }

    /// <summary>The raw response body, truncated to <see cref="MaxBodyLength"/> characters.</summary>
    public string? ResponseBody { get; init; }

    /// <summary>True when <see cref="ResponseBody"/> was cut off.</summary>
    public bool ResponseTruncated { get; init; }

    /// <summary>The HTTP status code, when a response was received.</summary>
    public int? StatusCode { get; init; }

    /// <summary>Wall clock duration of the call measured by the client.</summary>
    public double? ElapsedMs { get; init; }

    /// <summary>Upper bound of the response body kept for diagnostics.</summary>
    public const int MaxBodyLength = 32 * 1024;
}

/// <summary>
/// The outcome of a Kev call: either a value or a typed error, always with the diagnostics data of
/// the attempt so the panel can show the real payloads on success and on failure alike.
/// </summary>
/// <typeparam name="T">Type of the successful value.</typeparam>
public sealed class KevResult<T>
{
    private KevResult(bool isSuccess, T? value, KevError? error, KevDiagnostics diagnostics)
    {
        IsSuccess = isSuccess;
        Value = value;
        Error = error;
        Diagnostics = diagnostics;
    }

    /// <summary>True when <see cref="Value"/> holds the model's answer.</summary>
    public bool IsSuccess { get; }

    /// <summary>The value, set only when <see cref="IsSuccess"/> is true.</summary>
    public T? Value { get; }

    /// <summary>The error, set only when <see cref="IsSuccess"/> is false.</summary>
    public KevError? Error { get; }

    /// <summary>Request and response data of the attempt; never contains headers or secrets.</summary>
    public KevDiagnostics Diagnostics { get; }

    public static KevResult<T> Success(T value, KevDiagnostics diagnostics) =>
        new(true, value, null, diagnostics);

    public static KevResult<T> Failure(KevError error, KevDiagnostics diagnostics) =>
        new(false, default, error, diagnostics);
}
