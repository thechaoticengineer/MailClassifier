using System.Net;
using System.Text.Json;
using MailClassifier.Web.Configuration;
using MailClassifier.Web.Services;

namespace MailClassifier.Tests.Kev;

/// <summary>
/// Covers the wire contract, the response mapping and the error taxonomy of <see cref="KevClient"/>.
/// </summary>
public class KevClientTests
{
    private const string Subject = "Request to correct invoice 2026/09/14";
    private const string Body = "Hello, invoice 2026/09/14 has the wrong tax ID. Could you correct it?";

    [Fact]
    public async Task ClassifyAsyncSendsExactlyOnePostMatchingTheDocumentedSchema()
    {
        var handler = StubHttpMessageHandler.Json(KevResponses.Complete);
        var client = KevClientFactory.Create(handler);
        var rules = DefaultRules.Create();

        var result = await client.ClassifyAsync(Subject, Body, rules, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("/v1/systemone", request.Uri.AbsolutePath);
        Assert.Null(request.Authorization);

        using var document = JsonDocument.Parse(request.Body!);
        var root = document.RootElement;

        Assert.Equal("kev-latest", root.GetProperty("model").GetString());
        Assert.Equal(Subject, root.GetProperty("state").GetProperty("subject").GetString());
        Assert.Equal(Body, root.GetProperty("state").GetProperty("body").GetString());

        var questions = root.GetProperty("questions");
        Assert.Equal(2, questions.EnumerateObject().Count());

        var mailType = questions.GetProperty("mail_type");
        Assert.Equal("choice", mailType.GetProperty("type").GetString());
        Assert.False(string.IsNullOrWhiteSpace(mailType.GetProperty("instructions").GetString()));
        var categoryCriteria = mailType.GetProperty("criteria");
        Assert.Equal(
            DefaultRules.CategoryIds,
            categoryCriteria.EnumerateObject().Select(property => property.Name).ToList());
        Assert.All(
            categoryCriteria.EnumerateObject(),
            property => Assert.False(string.IsNullOrWhiteSpace(property.Value.GetString())));

        var urgency = questions.GetProperty("urgency");
        Assert.Equal("choice", urgency.GetProperty("type").GetString());
        Assert.False(string.IsNullOrWhiteSpace(urgency.GetProperty("instructions").GetString()));
        var urgencyCriteria = urgency.GetProperty("criteria");
        Assert.Equal(
            DefaultRules.UrgencyIds,
            urgencyCriteria.EnumerateObject().Select(property => property.Name).ToList());
        Assert.All(
            urgencyCriteria.EnumerateObject(),
            property => Assert.False(string.IsNullOrWhiteSpace(property.Value.GetString())));

        // The questions are answered in one forward pass, so neither may refer to the other.
        Assert.NotEqual(
            mailType.GetProperty("instructions").GetString(),
            urgency.GetProperty("instructions").GetString());
    }

    [Fact]
    public async Task ClassifyAsyncMapsACompleteAnswer()
    {
        var handler = StubHttpMessageHandler.Json(KevResponses.Complete);
        var client = KevClientFactory.Create(handler);

        var result = await client.ClassifyAsync(
            Subject,
            Body,
            DefaultRules.Create(),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);

        var classification = result.Value!;
        Assert.Equal("invoice", classification.CategoryId);
        Assert.Equal("normal", classification.UrgencyId);
        Assert.Equal("kev-latest", classification.ModelName);
        Assert.Equal(0.82, classification.CategoryConfidence!.Value, 6);
        Assert.Equal(0.44, classification.UrgencyConfidence!.Value, 6);
        Assert.Equal(512, classification.Usage!.InputTokens);
        Assert.Equal(173, classification.Usage.OutputTokens);
        Assert.Equal(812.4, classification.LatencyMs!.Value, 6);

        Assert.Equal(10, classification.CategoryProbabilities.Count);
        Assert.Equal("invoice", classification.CategoryProbabilities[0].OptionId);
        Assert.Equal(0.61, classification.CategoryProbabilities[0].Probability, 6);
        Assert.Equal("payment", classification.CategoryProbabilities[1].OptionId);

        // Highest probability first.
        Assert.Equal(
            classification.CategoryProbabilities.Select(entry => entry.Probability).OrderByDescending(value => value),
            classification.CategoryProbabilities.Select(entry => entry.Probability));

        Assert.Equal(4, classification.UrgencyProbabilities.Count);
        Assert.Equal("normal", classification.UrgencyProbabilities[0].OptionId);
        Assert.Equal(0.55, classification.UrgencyProbabilities[0].Probability, 6);
    }

    [Fact]
    public async Task ClassifyAsyncMapsTheOtherCategoryLikeAnyOtherWinningChoice()
    {
        var handler = StubHttpMessageHandler.Json(KevResponses.OtherCategory);
        var client = KevClientFactory.Create(handler);

        var result = await client.ClassifyAsync(
            Subject,
            Body,
            DefaultRules.Create(),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        var classification = result.Value!;
        Assert.Equal("other", classification.CategoryId);
        Assert.Equal("low", classification.UrgencyId);
        Assert.Equal(0.31, classification.CategoryConfidence!.Value, 6);

        // Only the options the server reported are listed, "other" first because it won.
        Assert.Equal(
            new[] { "other", "meeting", "incident" },
            classification.CategoryProbabilities.Select(entry => entry.OptionId));
    }

    [Fact]
    public async Task ClassifyAsyncSucceedsWithAnEmptyProbabilityListWhenNoneWereReported()
    {
        var handler = StubHttpMessageHandler.Json(KevResponses.WithoutProbabilities);
        var client = KevClientFactory.Create(handler);

        var result = await client.ClassifyAsync(
            Subject,
            Body,
            DefaultRules.Create(),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        var classification = result.Value!;
        Assert.Equal("delivery", classification.CategoryId);
        Assert.Equal("high", classification.UrgencyId);
        Assert.Empty(classification.CategoryProbabilities);
        Assert.Empty(classification.UrgencyProbabilities);
        Assert.Null(classification.CategoryConfidence);
        Assert.Null(classification.Usage);
        Assert.Null(classification.LatencyMs);
    }

    [Theory]
    [InlineData(KevResponses.InvalidJson)]
    [InlineData(KevResponses.WithoutAnswers)]
    [InlineData(KevResponses.WithoutUrgencyQuestion)]
    [InlineData(KevResponses.UnknownChoice)]
    [InlineData(KevResponses.EmptyChoice)]
    public async Task ClassifyAsyncReportsMalformedResponsesWithoutThrowingOrInventingAResult(string body)
    {
        var handler = StubHttpMessageHandler.Json(body);
        var client = KevClientFactory.Create(handler);

        var result = await client.ClassifyAsync(
            Subject,
            Body,
            DefaultRules.Create(),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Value);
        Assert.Equal(KevErrorKind.MalformedResponse, result.Error!.Kind);
        Assert.False(string.IsNullOrWhiteSpace(result.Error.TechnicalDetail));
        Assert.False(string.IsNullOrWhiteSpace(result.Error.UserMessage));

        // The raw payload stays available for the diagnostics panel.
        Assert.Equal(body, result.Diagnostics.ResponseBody);
    }

    [Fact]
    public async Task ClassifyAsyncReportsANonSuccessStatusAsAnHttpError()
    {
        var handler = StubHttpMessageHandler.Json(
            "{\"detail\":\"criteria must have 1..255 options\"}",
            HttpStatusCode.UnprocessableEntity);
        var client = KevClientFactory.Create(handler);

        var result = await client.ClassifyAsync(
            Subject,
            Body,
            DefaultRules.Create(),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(KevErrorKind.HttpError, result.Error!.Kind);
        Assert.Contains("422", result.Error.TechnicalDetail, StringComparison.Ordinal);
        Assert.Contains("criteria must have", result.Error.TechnicalDetail, StringComparison.Ordinal);
        Assert.Contains("422", result.Error.UserMessage, StringComparison.Ordinal);
        Assert.Equal(422, result.Diagnostics.StatusCode);
    }

    [Fact]
    public async Task ClassifyAsyncReportsATransportFailureAsNoConnection()
    {
        var handler = StubHttpMessageHandler.Throwing(
            () => new HttpRequestException("Connection refused (127.0.0.1:8009)"));
        var client = KevClientFactory.Create(handler);

        var result = await client.ClassifyAsync(
            Subject,
            Body,
            DefaultRules.Create(),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(KevErrorKind.NoConnection, result.Error!.Kind);
        Assert.Contains("127.0.0.1:8009", result.Error.UserMessage, StringComparison.Ordinal);
        Assert.Null(result.Diagnostics.StatusCode);
        Assert.NotNull(result.Diagnostics.RequestJson);
    }

    [Fact]
    public async Task ClassifyAsyncReportsACancelledCallerTokenAsCanceled()
    {
        using var cancellation = new CancellationTokenSource();
        var handler = StubHttpMessageHandler.Custom(async (_, token) =>
        {
            await cancellation.CancelAsync();
            await Task.Delay(Timeout.Infinite, token);
            throw new InvalidOperationException("unreachable");
        });

        var client = KevClientFactory.Create(handler);

        var result = await client.ClassifyAsync(Subject, Body, DefaultRules.Create(), cancellation.Token);

        Assert.False(result.IsSuccess);
        Assert.Equal(KevErrorKind.Canceled, result.Error!.Kind);
        Assert.Null(result.Value);
    }

    [Fact]
    public async Task ClassifyAsyncReportsAnElapsedHttpTimeoutAsTimeout()
    {
        var handler = StubHttpMessageHandler.NeverAnswering();
        var client = KevClientFactory.Create(handler, timeout: TimeSpan.FromMilliseconds(150));

        var result = await client.ClassifyAsync(
            Subject,
            Body,
            DefaultRules.Create(),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(KevErrorKind.Timeout, result.Error!.Kind);
        Assert.Contains("120", result.Error.UserMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ClassifyAsyncRejectsAnEmptyBodyWithoutCallingTheServer()
    {
        var handler = StubHttpMessageHandler.Json(KevResponses.Complete);
        var client = KevClientFactory.Create(handler);

        var result = await client.ClassifyAsync(
            Subject,
            "   ",
            DefaultRules.Create(),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(KevErrorKind.InvalidRequest, result.Error!.Kind);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task ClassifyAsyncRejectsUnusableRulesWithoutCallingTheServer()
    {
        var handler = StubHttpMessageHandler.Json(KevResponses.Complete);
        var client = KevClientFactory.Create(handler);

        var rules = DefaultRules.Create();
        rules.MailTypeInstructions = "   ";

        var result = await client.ClassifyAsync(Subject, Body, rules, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(KevErrorKind.InvalidRequest, result.Error!.Kind);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task ClassifyAsyncExposesTheExactRequestAndResponseForDiagnostics()
    {
        var handler = StubHttpMessageHandler.Json(KevResponses.Complete);
        var client = KevClientFactory.Create(handler);

        var result = await client.ClassifyAsync(
            Subject,
            Body,
            DefaultRules.Create(),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        var sent = Assert.Single(handler.Requests).Body;
        Assert.Equal(sent, result.Diagnostics.RequestJson);
        Assert.Equal(KevResponses.Complete, result.Diagnostics.ResponseBody);
        Assert.False(result.Diagnostics.ResponseTruncated);
        Assert.Equal(200, result.Diagnostics.StatusCode);
        Assert.Equal("POST http://127.0.0.1:8009/v1/systemone", result.Diagnostics.Endpoint);
        Assert.NotNull(result.Diagnostics.ElapsedMs);
    }

    [Fact]
    public async Task ClassifyAsyncTruncatesAnOversizedResponseBodyForDiagnostics()
    {
        var oversized = new string('x', KevDiagnostics.MaxBodyLength + 500);
        var handler = StubHttpMessageHandler.Json(oversized);
        var client = KevClientFactory.Create(handler);

        var result = await client.ClassifyAsync(
            Subject,
            Body,
            DefaultRules.Create(),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(KevErrorKind.MalformedResponse, result.Error!.Kind);
        Assert.True(result.Diagnostics.ResponseTruncated);
        Assert.Equal(KevDiagnostics.MaxBodyLength, result.Diagnostics.ResponseBody!.Length);
    }

    [Fact]
    public async Task CheckConnectionAsyncReportsTheModelNamesFromTheModelsEndpoint()
    {
        var handler = StubHttpMessageHandler.Json(KevResponses.Models);
        var client = KevClientFactory.Create(handler);

        var result = await client.CheckConnectionAsync(CancellationToken.None);

        Assert.True(result.IsSuccess);
        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("/v1/models", request.Uri.AbsolutePath);
        Assert.Null(request.Body);

        Assert.Equal(KevClientFactory.BaseAddress, result.Value!.BaseAddress);
        Assert.Equal("kev-latest", result.Value.ConfiguredModel);
        Assert.Equal(new[] { "kev-latest", "jaredpalmer/kev-0.8b" }, result.Value.AvailableModels);
    }

    [Fact]
    public async Task CheckConnectionAsyncStillSucceedsWhenTheBodyCannotBeParsed()
    {
        var handler = StubHttpMessageHandler.Json("not json at all");
        var client = KevClientFactory.Create(handler);

        var result = await client.CheckConnectionAsync(CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value!.AvailableModels);
    }

    [Fact]
    public async Task CheckConnectionAsyncReportsAnUnreachableServer()
    {
        var handler = StubHttpMessageHandler.Throwing(() => new HttpRequestException("Connection refused"));
        var client = KevClientFactory.Create(handler);

        var result = await client.CheckConnectionAsync(CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(KevErrorKind.NoConnection, result.Error!.Kind);
        Assert.Null(result.Value);
    }

    [Fact]
    public async Task CheckConnectionAsyncReportsANonSuccessStatusAsAnHttpError()
    {
        var handler = StubHttpMessageHandler.Json("{\"detail\":\"missing or invalid API key\"}", HttpStatusCode.Unauthorized);
        var client = KevClientFactory.Create(handler);

        var result = await client.CheckConnectionAsync(CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(KevErrorKind.HttpError, result.Error!.Kind);
        Assert.Equal(401, result.Diagnostics.StatusCode);
    }
}
