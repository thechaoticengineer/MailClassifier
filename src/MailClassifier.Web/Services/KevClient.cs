using System.Diagnostics;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using MailClassifier.Web.Configuration;
using MailClassifier.Web.Models;
using MailClassifier.Web.Models.Kev;
using Microsoft.Extensions.Options;

namespace MailClassifier.Web.Services;

/// <summary>
/// Typed HttpClient for the local Kev server.
///
/// The contract was re-checked against github.com/jaredpalmer/kev (kev/api.py, kev/serve.py and
/// README.md) on 2026-09-23 and matches the accepted contract: POST /v1/systemone takes
/// {"state", "model", "questions"}, a "choice" question needs 1..255 criteria entries, the answer
/// carries "choice", "probabilities" and "confidence", and GET /v1/models returns model cards.
/// Two observations worth recording, neither of which changes the accepted contract:
/// - "latency_ms" is produced as round(seconds * 1000, 1), so it can have a decimal part even
///   though the README example prints a whole number; it is therefore read as a double.
/// - GET /v1/models returns {"models": [{"name", "description", "release_date", ...}]}; only the
///   names are used here.
/// </summary>
public sealed class KevClient : IKevClient
{
    /// <summary>Question id of the mail type question. The model never sees the id itself.</summary>
    public const string MailTypeQuestionId = "mail_type";

    /// <summary>Question id of the urgency question. The model never sees the id itself.</summary>
    public const string UrgencyQuestionId = "urgency";

    private const string SystemOnePath = "v1/systemone";
    private const string ModelsPath = "v1/models";
    private const string ChoiceQuestionType = "choice";
    private const int HttpErrorExcerptLength = 500;
    private const int LoggedSubjectLength = 40;

    private readonly HttpClient _httpClient;
    private readonly KevOptions _options;
    private readonly ILogger<KevClient> _logger;

    public KevClient(HttpClient httpClient, IOptions<KevOptions> options, ILogger<KevClient> logger)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<KevResult<ClassificationResult>> ClassifyAsync(
        string subject,
        string body,
        ClassificationRules rules,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(rules);

        if (ValidateInput(body, rules) is { } invalid)
        {
            return KevResult<ClassificationResult>.Failure(
                invalid,
                new KevDiagnostics { Endpoint = DescribeEndpoint(HttpMethod.Post, SystemOnePath) });
        }

        var request = BuildRequest(subject, body, rules);

        // Serialised exactly once: the same string is sent and shown in the diagnostics panel.
        var requestJson = JsonSerializer.Serialize(request, KevJson.Options);

        _logger.LogInformation(
            "Classifying an email with Kev at {BaseAddress} using model {Model} (subject \"{SubjectExcerpt}\", body length {BodyLength}).",
            DescribeBaseAddress(),
            _options.Model,
            Excerpt(subject, LoggedSubjectLength),
            body.Length);

        var transport = await SendAsync(HttpMethod.Post, SystemOnePath, requestJson, cancellationToken)
            .ConfigureAwait(false);

        return transport.IsSuccess
            ? MapAnswers(transport.Value!, rules, transport.Diagnostics)
            : KevResult<ClassificationResult>.Failure(transport.Error!, transport.Diagnostics);
    }

    /// <inheritdoc />
    public async Task<KevResult<KevConnectionInfo>> CheckConnectionAsync(CancellationToken cancellationToken = default)
    {
        var transport = await SendAsync(HttpMethod.Get, ModelsPath, requestJson: null, cancellationToken)
            .ConfigureAwait(false);

        if (!transport.IsSuccess)
        {
            return KevResult<KevConnectionInfo>.Failure(transport.Error!, transport.Diagnostics);
        }

        // A reachable server whose body cannot be parsed still counts as reachable; the model
        // names are simply reported as unknown rather than guessed.
        var modelNames = new List<string>();
        try
        {
            var parsed = JsonSerializer.Deserialize<KevModelsResponse>(transport.Value!, KevJson.Options);
            if (parsed?.Models is { } models)
            {
                modelNames.AddRange(models
                    .Select(model => model.Name)
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .Select(name => name!));
            }
        }
        catch (JsonException)
        {
            modelNames.Clear();
        }

        var info = new KevConnectionInfo(DescribeBaseAddress(), _options.Model, modelNames);
        return KevResult<KevConnectionInfo>.Success(info, transport.Diagnostics);
    }

    private KevError? ValidateInput(string body, ClassificationRules rules)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return new KevError(
                KevErrorKind.InvalidRequest,
                "The email body is empty; nothing was sent to Kev.",
                "Treść wiadomości nie może być pusta.");
        }

        var ruleErrors = rules.Validate();
        if (ruleErrors.Count > 0)
        {
            return new KevError(
                KevErrorKind.InvalidRequest,
                $"The classification rules are not usable: {ruleErrors.Count} validation error(s).",
                $"Reguły klasyfikacji są nieprawidłowe: {string.Join(" ", ruleErrors)}");
        }

        if (_options.GetValidationErrors() is { Count: > 0 } optionErrors)
        {
            return new KevError(
                KevErrorKind.InvalidRequest,
                $"The Kev configuration is not usable: {string.Join(" ", optionErrors)}",
                "Konfiguracja połączenia z serwerem Kev jest nieprawidłowa.");
        }

        return null;
    }

    private KevSystemOneRequest BuildRequest(string subject, string body, ClassificationRules rules) => new()
    {
        Model = _options.Model,
        State = new KevEmailState { Subject = subject ?? string.Empty, Body = body },
        Questions = new Dictionary<string, KevChoiceQuestion>(StringComparer.Ordinal)
        {
            [MailTypeQuestionId] = new()
            {
                Type = ChoiceQuestionType,
                Instructions = rules.MailTypeInstructions,
                Criteria = rules.Categories.ToDictionary(
                    category => category.Id,
                    category => category.Description,
                    StringComparer.Ordinal),
            },
            [UrgencyQuestionId] = new()
            {
                Type = ChoiceQuestionType,
                Instructions = rules.UrgencyInstructions,
                Criteria = rules.UrgencyLevels.ToDictionary(
                    level => level.Id,
                    level => level.Description,
                    StringComparer.Ordinal),
            },
        },
    };

    /// <summary>
    /// Performs one call and buffers the response once. The successful value is the untouched
    /// response body used for deserialization, while the diagnostics carry a redacted and capped
    /// copy of it. Headers are never captured, so the Authorization header cannot leak.
    /// </summary>
    private async Task<KevResult<string>> SendAsync(
        HttpMethod method,
        string path,
        string? requestJson,
        CancellationToken cancellationToken)
    {
        var endpoint = DescribeEndpoint(method, path);
        var stopwatch = Stopwatch.StartNew();
        string? diagnosticResponse = null;
        var truncated = false;
        int? statusCode = null;

        KevDiagnostics Diagnostics() => new()
        {
            Endpoint = endpoint,
            RequestJson = requestJson is null ? null : Redact(requestJson),
            ResponseBody = diagnosticResponse,
            ResponseTruncated = truncated,
            StatusCode = statusCode,
            ElapsedMs = stopwatch.Elapsed.TotalMilliseconds,
        };

        try
        {
            using var request = new HttpRequestMessage(method, path);
            if (requestJson is not null)
            {
                request.Content = new StringContent(requestJson, Encoding.UTF8, "application/json");
            }

            using var response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            statusCode = (int)response.StatusCode;

            var rawBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            stopwatch.Stop();

            (diagnosticResponse, truncated) = Cap(Redact(rawBody));

            _logger.LogInformation(
                "Kev {Method} {Path} at {BaseAddress} (model {Model}) returned {StatusCode} in {ElapsedMs} ms.",
                method.Method,
                path,
                DescribeBaseAddress(),
                _options.Model,
                statusCode,
                Math.Round(stopwatch.Elapsed.TotalMilliseconds, 1));

            if (!response.IsSuccessStatusCode)
            {
                return KevResult<string>.Failure(
                    new KevError(
                        KevErrorKind.HttpError,
                        $"Kev returned HTTP {statusCode} ({response.ReasonPhrase}). Body excerpt: {Excerpt(diagnosticResponse, HttpErrorExcerptLength)}",
                        $"Serwer Kev zwrócił błąd HTTP {statusCode}. Sprawdź konfigurację i log serwera, a potem spróbuj ponownie."),
                    Diagnostics());
            }

            return KevResult<string>.Success(rawBody, Diagnostics());
        }
        catch (OperationCanceledException exception)
        {
            stopwatch.Stop();

            // Only the caller's token tells a user cancellation apart from the HttpClient timeout,
            // because both surface as an OperationCanceledException.
            if (cancellationToken.IsCancellationRequested)
            {
                return KevResult<string>.Failure(
                    new KevError(
                        KevErrorKind.Canceled,
                        "The caller cancelled the Kev call.",
                        "Klasyfikacja została przerwana."),
                    Diagnostics());
            }

            return KevResult<string>.Failure(
                new KevError(
                    KevErrorKind.Timeout,
                    $"The Kev call timed out after {_options.TimeoutSeconds} s: {exception.Message}",
                    $"Serwer Kev nie odpowiedział w ciągu {_options.TimeoutSeconds} s. Spróbuj ponownie."),
                Diagnostics());
        }
        catch (HttpRequestException exception)
        {
            stopwatch.Stop();
            return KevResult<string>.Failure(NoConnection(exception.Message), Diagnostics());
        }
        catch (SocketException exception)
        {
            stopwatch.Stop();
            return KevResult<string>.Failure(NoConnection(exception.Message), Diagnostics());
        }
    }

    private KevError NoConnection(string detail) => new(
        KevErrorKind.NoConnection,
        $"Could not reach Kev at {DescribeBaseAddress()}: {detail}",
        $"Nie udało się połączyć z serwerem Kev pod adresem {DescribeBaseAddress()}. Sprawdź, czy serwer jest uruchomiony.");

    private KevResult<ClassificationResult> MapAnswers(
        string rawBody,
        ClassificationRules rules,
        KevDiagnostics diagnostics)
    {
        KevSystemOneResponse? response;
        try
        {
            response = JsonSerializer.Deserialize<KevSystemOneResponse>(rawBody, KevJson.Options);
        }
        catch (JsonException exception)
        {
            return Malformed($"The response body is not valid JSON: {Redact(exception.Message)}", diagnostics);
        }

        if (response is null)
        {
            return Malformed("The response body was empty.", diagnostics);
        }

        if (response.Answers is not { Count: > 0 } answers)
        {
            return Malformed("The response contains no \"answers\" object.", diagnostics);
        }

        var categoryIds = rules.Categories.Select(category => category.Id).ToList();
        var urgencyIds = rules.UrgencyLevels.Select(level => level.Id).ToList();

        if (!ReadChoice(answers, MailTypeQuestionId, categoryIds, out var categoryId, out var categoryError))
        {
            return Malformed(categoryError!, diagnostics);
        }

        if (!ReadChoice(answers, UrgencyQuestionId, urgencyIds, out var urgencyId, out var urgencyError))
        {
            return Malformed(urgencyError!, diagnostics);
        }

        var mailTypeAnswer = answers[MailTypeQuestionId];
        var urgencyAnswer = answers[UrgencyQuestionId];

        var result = new ClassificationResult
        {
            CategoryId = categoryId!,
            UrgencyId = urgencyId!,
            CategoryProbabilities = MapProbabilities(mailTypeAnswer.Probabilities, categoryIds),
            UrgencyProbabilities = MapProbabilities(urgencyAnswer.Probabilities, urgencyIds),
            CategoryConfidence = Finite(mailTypeAnswer.Confidence),
            UrgencyConfidence = Finite(urgencyAnswer.Confidence),
            ModelName = response.Model,
            Usage = response.Usage is { InputTokens: { } input, OutputTokens: { } output }
                ? new ClassificationUsage(input, output)
                : null,
            LatencyMs = Finite(response.LatencyMs),
        };

        return KevResult<ClassificationResult>.Success(result, diagnostics);
    }

    private static bool ReadChoice(
        IReadOnlyDictionary<string, KevAnswer> answers,
        string questionId,
        IReadOnlyList<string> optionIds,
        out string? choice,
        out string? error)
    {
        choice = null;

        if (!answers.TryGetValue(questionId, out var answer) || answer is null)
        {
            error = $"The response has no answer for the \"{questionId}\" question.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(answer.Choice))
        {
            error = $"The \"{questionId}\" answer carries no choice.";
            return false;
        }

        if (!optionIds.Contains(answer.Choice, StringComparer.Ordinal))
        {
            error = $"The \"{questionId}\" answer chose \"{answer.Choice}\", which is not one of the configured options.";
            return false;
        }

        choice = answer.Choice;
        error = null;
        return true;
    }

    /// <summary>
    /// Maps the reported probabilities onto the configured options, highest first. Keys the
    /// configuration does not know are dropped, non-finite values are ignored and values are
    /// bounded to 0..1. Missing probabilities yield an empty list; no value is ever invented.
    /// </summary>
    private static IReadOnlyList<OptionProbability> MapProbabilities(
        IReadOnlyDictionary<string, double?>? probabilities,
        IReadOnlyList<string> optionIds)
    {
        if (probabilities is not { Count: > 0 })
        {
            return [];
        }

        var mapped = new List<(OptionProbability Entry, int CanonicalIndex)>();
        for (var index = 0; index < optionIds.Count; index++)
        {
            var optionId = optionIds[index];
            if (!probabilities.TryGetValue(optionId, out var value) || value is not { } probability)
            {
                continue;
            }

            if (!double.IsFinite(probability))
            {
                continue;
            }

            mapped.Add((new OptionProbability(optionId, Math.Clamp(probability, 0d, 1d)), index));
        }

        return mapped
            .OrderByDescending(item => item.Entry.Probability)
            .ThenBy(item => item.CanonicalIndex)
            .Select(item => item.Entry)
            .ToList();
    }

    private static double? Finite(double? value) => value is { } number && double.IsFinite(number) ? number : null;

    private static KevResult<ClassificationResult> Malformed(string detail, KevDiagnostics diagnostics) =>
        KevResult<ClassificationResult>.Failure(
            new KevError(
                KevErrorKind.MalformedResponse,
                detail,
                "Odpowiedź serwera Kev ma nieoczekiwany format i nie można jej odczytać. Spróbuj ponownie."),
            diagnostics);

    /// <summary>
    /// Removes the configured API key from any text that is shown or logged. The key is only ever
    /// sent in the Authorization header, so this only guards against a server echoing it back, or
    /// against the key appearing inside the pasted email. Keeping the secret out wins over showing
    /// a byte exact payload in the diagnostics panel.
    /// </summary>
    private string Redact(string text) =>
        string.IsNullOrEmpty(_options.ApiKey) || !text.Contains(_options.ApiKey, StringComparison.Ordinal)
            ? text
            : text.Replace(_options.ApiKey, "[REDACTED]", StringComparison.Ordinal);

    private static (string Text, bool Truncated) Cap(string text) =>
        text.Length <= KevDiagnostics.MaxBodyLength
            ? (text, false)
            : (text[..KevDiagnostics.MaxBodyLength], true);

    private static string Excerpt(string? text, int length)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        return text.Length <= length ? text : string.Concat(text.AsSpan(0, length), "…");
    }

    private string DescribeBaseAddress() => _httpClient.BaseAddress?.ToString() ?? _options.BaseAddress;

    private string DescribeEndpoint(HttpMethod method, string path)
    {
        var url = _httpClient.BaseAddress is { } baseAddress ? new Uri(baseAddress, path).ToString() : path;
        return $"{method.Method} {url}";
    }
}
