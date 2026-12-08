using MailClassifier.Web.Configuration;
using MailClassifier.Web.Models;
using MailClassifier.Web.Services;

namespace MailClassifier.Tests;

public class ClassificationServiceTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\n\t  \r\n")]
    public async Task ClassifyAsync_RejectsEmptyBodyWithoutCallingKev(string body)
    {
        var kev = new RecordingKevClient();
        var service = new ClassificationService(kev);

        var outcome = await service.ClassifyAsync("Subject", body, DefaultRules.Create(), CancellationToken.None);

        Assert.False(outcome.IsSuccess);
        Assert.Null(outcome.Result);
        Assert.Equal(KevErrorKind.InvalidRequest, outcome.Error!.Kind);
        Assert.Contains("The email body is required", outcome.UserMessage);
        Assert.Equal(0, kev.ClassifyCallCount);
    }

    [Fact]
    public async Task ClassifyAsync_RejectsInvalidRulesWithoutCallingKev()
    {
        var kev = new RecordingKevClient();
        var service = new ClassificationService(kev);

        var rules = DefaultRules.Create();
        rules.Categories.First(category => category.Id == "refund").Description = "   ";
        rules.UrgencyInstructions = string.Empty;

        var outcome = await service.ClassifyAsync("Subject", "The email body.", rules, CancellationToken.None);

        Assert.False(outcome.IsSuccess);
        Assert.Equal(KevErrorKind.InvalidRequest, outcome.Error!.Kind);
        Assert.Contains("The classification rules are invalid", outcome.UserMessage);
        Assert.Equal(0, kev.ClassifyCallCount);
    }

    [Fact]
    public async Task ClassifyAsync_PassesTrimmedEmailAndRulesToTheClient()
    {
        var kev = new RecordingKevClient
        {
            Response = KevResult<ClassificationResult>.Success(SampleResult(), SampleDiagnostics()),
        };
        var service = new ClassificationService(kev);
        var rules = DefaultRules.Create();

        await service.ClassifyAsync("  Subject  ", "  The email body.  ", rules, CancellationToken.None);

        Assert.Equal(1, kev.ClassifyCallCount);
        Assert.Equal("Subject", kev.LastSubject);
        Assert.Equal("The email body.", kev.LastBody);
        Assert.Same(rules, kev.LastRules);
    }

    [Fact]
    public async Task ClassifyAsync_PassesCancellationTokenThrough()
    {
        using var cancellation = new CancellationTokenSource();
        var kev = new RecordingKevClient
        {
            Response = KevResult<ClassificationResult>.Success(SampleResult(), SampleDiagnostics()),
        };
        var service = new ClassificationService(kev);

        await service.ClassifyAsync("Subject", "Message.", DefaultRules.Create(), cancellation.Token);

        Assert.Equal(cancellation.Token, kev.LastCancellationToken);
    }

    [Fact]
    public async Task ClassifyAsync_ReturnsMappedResultOnSuccess()
    {
        var result = SampleResult();
        var diagnostics = SampleDiagnostics();
        var kev = new RecordingKevClient
        {
            Response = KevResult<ClassificationResult>.Success(result, diagnostics),
        };
        var service = new ClassificationService(kev);
        var rules = DefaultRules.Create();

        var outcome = await service.ClassifyAsync("Subject", "The email body.", rules, CancellationToken.None);

        Assert.True(outcome.IsSuccess);
        Assert.Same(result, outcome.Result);
        Assert.Null(outcome.Error);
        Assert.Same(diagnostics, outcome.Diagnostics);
        Assert.Same(rules, outcome.Rules);
        Assert.True(outcome.TotalElapsedMs >= 0);
    }

    [Fact]
    public async Task ClassifyAsync_PassesErrorAndDiagnosticsThroughWithoutFabricatingAResult()
    {
        var diagnostics = new KevDiagnostics
        {
            Endpoint = "POST http://127.0.0.1:8009/v1/systemone",
            RequestJson = """{"model":"kev-latest"}""",
            ResponseBody = "Service Unavailable",
            StatusCode = 503,
        };
        var error = new KevError(
            KevErrorKind.HttpError,
            "The server answered with status 503.",
            "Kev returned HTTP 503.");
        var kev = new RecordingKevClient
        {
            Response = KevResult<ClassificationResult>.Failure(error, diagnostics),
        };
        var service = new ClassificationService(kev);

        var outcome = await service.ClassifyAsync("Subject", "Message.", DefaultRules.Create(), CancellationToken.None);

        Assert.False(outcome.IsSuccess);
        Assert.Null(outcome.Result);
        Assert.Same(error, outcome.Error);
        Assert.Equal("Kev returned HTTP 503.", outcome.UserMessage);
        Assert.Same(diagnostics, outcome.Diagnostics);
        Assert.Equal("""{"model":"kev-latest"}""", outcome.Diagnostics.RequestJson);
        Assert.Equal("Service Unavailable", outcome.Diagnostics.ResponseBody);
    }

    [Fact]
    public async Task ClassifyAsync_PassesCancellationErrorThrough()
    {
        var kev = new RecordingKevClient
        {
            Response = KevResult<ClassificationResult>.Failure(
                new KevError(KevErrorKind.Canceled, "Cancelled by the caller.", "Classification was canceled."),
                new KevDiagnostics()),
        };
        var service = new ClassificationService(kev);

        var outcome = await service.ClassifyAsync("Subject", "Message.", DefaultRules.Create(), CancellationToken.None);

        Assert.False(outcome.IsSuccess);
        Assert.Null(outcome.Result);
        Assert.Equal(KevErrorKind.Canceled, outcome.Error!.Kind);
        Assert.Equal("Classification was canceled.", outcome.UserMessage);
    }

    private static ClassificationResult SampleResult() => new()
    {
        CategoryId = "other",
        UrgencyId = "normal",
        CategoryProbabilities = [new OptionProbability("other", 0.7), new OptionProbability("invoice", 0.3)],
        UrgencyProbabilities = [new OptionProbability("normal", 0.9), new OptionProbability("low", 0.1)],
        CategoryConfidence = 0.7,
        UrgencyConfidence = 0.9,
        ModelName = "kev-latest",
        Usage = new ClassificationUsage(120, 20),
        LatencyMs = 412,
    };

    private static KevDiagnostics SampleDiagnostics() => new()
    {
        Endpoint = "POST http://127.0.0.1:8009/v1/systemone",
        RequestJson = """{"model":"kev-latest"}""",
        ResponseBody = """{"answers":{}}""",
        StatusCode = 200,
    };

    /// <summary>Stub client that records the calls it received and returns a canned result.</summary>
    private sealed class RecordingKevClient : IKevClient
    {
        public int ClassifyCallCount { get; private set; }

        public string? LastSubject { get; private set; }

        public string? LastBody { get; private set; }

        public ClassificationRules? LastRules { get; private set; }

        public CancellationToken LastCancellationToken { get; private set; }

        public KevResult<ClassificationResult>? Response { get; init; }

        public Task<KevResult<ClassificationResult>> ClassifyAsync(
            string subject,
            string body,
            ClassificationRules rules,
            CancellationToken cancellationToken = default)
        {
            ClassifyCallCount++;
            LastSubject = subject;
            LastBody = body;
            LastRules = rules;
            LastCancellationToken = cancellationToken;

            return Task.FromResult(
                Response ?? throw new InvalidOperationException("The test did not configure a response."));
        }

        public Task<KevResult<KevConnectionInfo>> CheckConnectionAsync(CancellationToken cancellationToken = default) =>
            throw new NotSupportedException("The classification service must not check the connection.");
    }
}
