using System.Text.Json;
using MailClassifier.Tests.Kev;
using MailClassifier.Web.Configuration;
using MailClassifier.Web.Models;
using MailClassifier.Web.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit.Abstractions;

namespace MailClassifier.Tests;

public sealed class SampleClassificationTests(ITestOutputHelper output)
{
    private static readonly IReadOnlyList<SampleEmail> EnglishSamples = new SampleEmailProvider().GetSamples();
    private static readonly IReadOnlyList<PolishEmail> PolishSamples =
        JsonSerializer.Deserialize<PolishEmail[]>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "polish-emails.json")),
            new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

    public static IEnumerable<object[]> SampleIds => EnglishSamples.Select(sample => new object[] { sample.Id });

    [Theory]
    [Trait("SampleLanguage", "English")]
    [MemberData(nameof(SampleIds))]
    public Task ClassifiesEnglishSample(string sampleId)
    {
        var sample = EnglishSamples.Single(email => email.Id == sampleId);
        return ClassifyAsync(sample.Id, sample.Subject, sample.Body);
    }

    [Theory]
    [Trait("SampleLanguage", "Polish")]
    [MemberData(nameof(SampleIds))]
    public Task ClassifiesPolishSample(string sampleId)
    {
        var sample = PolishSamples.Single(email => email.Id == sampleId);
        return ClassifyAsync(sample.Id, sample.Subject, sample.Body);
    }

    private async Task ClassifyAsync(string sampleId, string subject, string body)
    {
        var liveAddress = Environment.GetEnvironmentVariable("MAILCLASSIFIER_TEST_KEV_URL");
        var options = liveAddress is null ? new KevOptions() : new KevOptions
        {
            BaseAddress = liveAddress,
            ApiKey = Environment.GetEnvironmentVariable(KevOptions.ApiKeyEnvironmentVariable),
        };

        using var http = liveAddress is null
            ? new HttpClient(StubHttpMessageHandler.Json(KevResponses.Complete))
            : new HttpClient();
        http.BaseAddress = options.TryGetBaseUri()
            ?? throw new InvalidOperationException("The Kev test URL must be an absolute HTTP or HTTPS URL.");
        http.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);

        var client = new KevClient(http, Options.Create(options), NullLogger<KevClient>.Instance);
        var outcome = await new ClassificationService(client).ClassifyAsync(subject, body, DefaultRules.Create());

        Assert.True(outcome.IsSuccess, outcome.Error?.TechnicalDetail);
        Assert.Equal(200, outcome.Diagnostics.StatusCode);
        var result = Assert.IsType<ClassificationResult>(outcome.Result);
        Assert.Equal(DefaultRules.CategoryIds.Order(), result.CategoryProbabilities.Select(option => option.OptionId).Order());
        Assert.Equal(DefaultRules.UrgencyIds.Order(), result.UrgencyProbabilities.Select(option => option.OptionId).Order());

        using var request = JsonDocument.Parse(outcome.Diagnostics.RequestJson!);
        var state = request.RootElement.GetProperty("state");
        Assert.Equal(subject, state.GetProperty("subject").GetString());
        Assert.Equal(body, state.GetProperty("body").GetString());

        output.WriteLine(JsonSerializer.Serialize(new
        {
            sampleId,
            result.CategoryId,
            result.UrgencyId,
            result.CategoryConfidence,
            result.UrgencyConfidence,
            result.LatencyMs,
        }));
    }

    private sealed record PolishEmail(string Id, string Subject, string Body);
}
