using System.Text.Json;
using MailClassifier.Tests.Kev;
using MailClassifier.Web.Configuration;
using MailClassifier.Web.Localization;
using MailClassifier.Web.Models;
using MailClassifier.Web.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit.Abstractions;

namespace MailClassifier.Tests;

public sealed class SampleClassificationTests(ITestOutputHelper output)
{
    private static readonly SampleEmailProvider Samples = new();

    public static IEnumerable<object[]> SampleIds => Samples.GetSamples().Select(sample => new object[] { sample.Id });

    [Theory]
    [Trait("SampleLanguage", "English")]
    [MemberData(nameof(SampleIds))]
    public Task ClassifiesEnglishSample(string sampleId) => ClassifyAsync(AppLanguage.English, sampleId);

    [Theory]
    [Trait("SampleLanguage", "Polish")]
    [MemberData(nameof(SampleIds))]
    public Task ClassifiesPolishSample(string sampleId) => ClassifyAsync(AppLanguage.Polish, sampleId);

    private async Task ClassifyAsync(AppLanguage language, string sampleId)
    {
        var sample = Samples.GetSamples(language).Single(email => email.Id == sampleId);
        var rules = DefaultRules.Create(language);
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
        var outcome = await new ClassificationService(client).ClassifyAsync(sample.Subject, sample.Body, rules);

        Assert.True(outcome.IsSuccess, outcome.Error?.TechnicalDetail);
        Assert.Equal(200, outcome.Diagnostics.StatusCode);
        var result = Assert.IsType<ClassificationResult>(outcome.Result);
        Assert.Equal(DefaultRules.CategoryIds.Order(), result.CategoryProbabilities.Select(option => option.OptionId).Order());
        Assert.Equal(DefaultRules.UrgencyIds.Order(), result.UrgencyProbabilities.Select(option => option.OptionId).Order());

        using var request = JsonDocument.Parse(outcome.Diagnostics.RequestJson!);
        var state = request.RootElement.GetProperty("state");
        var questions = request.RootElement.GetProperty("questions");
        var category = questions.GetProperty("mail_type");
        var urgency = questions.GetProperty("urgency");
        Assert.Equal(sample.Subject, state.GetProperty("subject").GetString());
        Assert.Equal(sample.Body, state.GetProperty("body").GetString());
        Assert.Equal(rules.MailTypeInstructions, category.GetProperty("instructions").GetString());
        Assert.Equal(rules.UrgencyInstructions, urgency.GetProperty("instructions").GetString());
        Assert.Equal(rules.Categories[0].Description, category.GetProperty("criteria").GetProperty("invoice").GetString());
        Assert.Equal(rules.UrgencyLevels[0].Description, urgency.GetProperty("criteria").GetProperty("low").GetString());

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

}
