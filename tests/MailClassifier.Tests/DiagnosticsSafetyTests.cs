using System.Net;
using MailClassifier.Tests.Kev;
using MailClassifier.Web.Configuration;
using MailClassifier.Web.Models;
using MailClassifier.Web.Services;

namespace MailClassifier.Tests;

/// <summary>
/// Guards the diagnostics boundary: the optional API key must never reach the panel, and the
/// externally supplied payloads must stay plain text.
/// </summary>
public class DiagnosticsSafetyTests
{
    private const string SentinelApiKey = "kev-sentinel-key-9f2b41c7";

    [Fact]
    public async Task TheApiKeyNeverAppearsInTheDiagnosticsOfASuccessfulCall()
    {
        var handler = StubHttpMessageHandler.Json(KevResponses.Complete);
        var client = KevClientFactory.Create(handler, new KevOptions { ApiKey = SentinelApiKey });

        var result = await client.ClassifyAsync("Subject", "The email body.", DefaultRules.Create());

        Assert.True(result.IsSuccess);
        AssertNoCredential(result.Diagnostics);
        AssertNoCredential(RecordOf(result.Diagnostics));
    }

    [Fact]
    public async Task AServerThatEchoesTheApiKeyStillCannotShowItInTheDiagnostics()
    {
        var echoed = $$"""{"error": "invalid token {{SentinelApiKey}} for Authorization header"}""";
        var handler = StubHttpMessageHandler.Json(echoed, HttpStatusCode.Unauthorized);
        var client = KevClientFactory.Create(handler, new KevOptions { ApiKey = SentinelApiKey });

        var result = await client.ClassifyAsync("Subject", "The email body.", DefaultRules.Create());

        Assert.False(result.IsSuccess);
        Assert.Equal(KevErrorKind.HttpError, result.Error!.Kind);
        AssertNoCredential(result.Diagnostics);
        AssertNoCredential(RecordOf(result.Diagnostics));
        Assert.DoesNotContain(SentinelApiKey, result.Error.UserMessage, StringComparison.Ordinal);
        Assert.DoesNotContain(SentinelApiKey, result.Error.TechnicalDetail, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheConnectionCheckDiagnosticsCarryNoCredential()
    {
        var handler = StubHttpMessageHandler.Json("""{"models": [{"name": "kev-latest"}]}""");
        var client = KevClientFactory.Create(handler, new KevOptions { ApiKey = SentinelApiKey });

        var result = await client.CheckConnectionAsync();

        Assert.True(result.IsSuccess);
        AssertNoCredential(result.Diagnostics);
        AssertNoCredential(RecordOf(result.Diagnostics));
    }

    [Fact]
    public async Task AFailedCallStillProducesDiagnosticsForThePanel()
    {
        var handler = StubHttpMessageHandler.Json("<html><body><script>alert('xss')</script></body></html>", HttpStatusCode.InternalServerError);
        var client = KevClientFactory.Create(handler);

        var result = await client.ClassifyAsync("Subject", "The email body.", DefaultRules.Create());

        Assert.False(result.IsSuccess);
        Assert.Equal(500, result.Diagnostics.StatusCode);
        Assert.Contains("/v1/systemone", result.Diagnostics.Endpoint, StringComparison.Ordinal);
        Assert.NotNull(result.Diagnostics.RequestJson);

        // The body is shown exactly as it arrived; Razor text nodes encode it when rendering.
        Assert.Equal(
            "<html><body><script>alert('xss')</script></body></html>",
            JsonText.Format(result.Diagnostics.ResponseBody));
    }

    [Fact]
    public void TheDiagnosticsTypeExposesNoHttpHeaders()
    {
        var propertyNames = typeof(KevDiagnostics)
            .GetProperties()
            .Select(property => property.Name)
            .ToList();

        Assert.DoesNotContain(propertyNames, name => name.Contains("Header", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(propertyNames, name => name.Contains("Authorization", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(propertyNames, name => name.Contains("ApiKey", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void TheCallRecordExposesNoHttpHeaders()
    {
        var propertyNames = typeof(KevCallRecord)
            .GetProperties()
            .Select(property => property.Name)
            .ToList();

        Assert.DoesNotContain(propertyNames, name => name.Contains("Header", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(propertyNames, name => name.Contains("ApiKey", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void TheInteractiveComponentsRenderEverythingAsText()
    {
        var componentsDirectory = Path.Combine(RepositoryRoot(), "src", "MailClassifier.Web", "Components");
        var files = Directory.GetFiles(componentsDirectory, "*.razor", SearchOption.AllDirectories);

        Assert.NotEmpty(files);

        foreach (var file in files)
        {
            var source = File.ReadAllText(file);
            Assert.DoesNotContain("MarkupString", source, StringComparison.Ordinal);
            Assert.DoesNotContain("@((MarkupString)", source, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void TheCallLogPublishesTheLastRecordedCall()
    {
        var log = new KevCallLog();
        var changes = 0;
        log.Changed += () => changes++;

        Assert.Null(log.Last);

        log.Record(RecordOf(new KevDiagnostics { Endpoint = "GET http://127.0.0.1:8009/v1/models" }));
        Assert.Equal(1, changes);
        Assert.Equal("GET http://127.0.0.1:8009/v1/models", log.Last!.Diagnostics.Endpoint);

        log.Record(RecordOf(new KevDiagnostics { Endpoint = "POST http://127.0.0.1:8009/v1/systemone" }));
        Assert.Equal(2, changes);
        Assert.Equal("POST http://127.0.0.1:8009/v1/systemone", log.Last!.Diagnostics.Endpoint);
    }

    private static KevCallRecord RecordOf(KevDiagnostics diagnostics) => new()
    {
        OperationLabel = "Test",
        IsSuccess = true,
        StatusText = "Test",
        Diagnostics = diagnostics,
    };

    private static void AssertNoCredential(KevDiagnostics diagnostics)
    {
        // The key must be absent from every field, whatever produced the text.
        AssertNoKey(diagnostics.Endpoint);
        AssertNoKey(diagnostics.RequestJson);
        AssertNoKey(diagnostics.ResponseBody);
        AssertNoKey(JsonText.Format(diagnostics.RequestJson));
        AssertNoKey(JsonText.Format(diagnostics.ResponseBody));

        // The application never captures headers, so nothing it builds itself may mention them.
        // The response body is excluded on purpose: a server is free to use those words in its own
        // error text, and echoing that back is not a leak as long as the key itself is redacted.
        AssertNoHeaderCapture(diagnostics.Endpoint);
        AssertNoHeaderCapture(diagnostics.RequestJson);
    }

    private static void AssertNoCredential(KevCallRecord record)
    {
        AssertNoCredential(record.Diagnostics);
        AssertNoKey(record.OperationLabel);
        AssertNoKey(record.StatusText);
        AssertNoHeaderCapture(record.OperationLabel);
        AssertNoHeaderCapture(record.StatusText);
    }

    private static void AssertNoKey(string? text)
    {
        if (text is not null)
        {
            Assert.DoesNotContain(SentinelApiKey, text, StringComparison.Ordinal);
        }
    }

    private static void AssertNoHeaderCapture(string? text)
    {
        if (text is null)
        {
            return;
        }

        Assert.DoesNotContain("Authorization", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Bearer", text, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Walks up from the test assembly until the solution file is found.</summary>
    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "MailClassifier.sln")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return directory!.FullName;
    }
}
