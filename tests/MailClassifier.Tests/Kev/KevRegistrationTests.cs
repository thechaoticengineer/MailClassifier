using MailClassifier.Web.Configuration;
using MailClassifier.Web.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MailClassifier.Tests.Kev;

/// <summary>
/// Covers the registration used by Program.cs: the "Kev" section binding, the typed HttpClient and
/// the handling of the optional API key, which must never reach the diagnostics data.
/// </summary>
public class KevRegistrationTests
{
    /// <summary>A key that would be easy to spot if it ever leaked into a payload or a message.</summary>
    private const string SentinelKey = "sentinel-kev-key-7f3ac1d9";

    private const string Subject = "Warehouse system outage";
    private const string Body = "The warehouse system has been down all morning. We cannot release shipments.";

    [Fact]
    public void RegistrationBindsTheKevSectionAndConfiguresTheTypedClient()
    {
        using var provider = BuildProvider(
            new Dictionary<string, string?>
            {
                ["Kev:BaseAddress"] = "http://localhost:9100",
                ["Kev:Model"] = "jaredpalmer/kev-0.8b",
                ["Kev:TimeoutSeconds"] = "45",
            },
            StubHttpMessageHandler.Json(KevResponses.Models));

        var options = provider.GetRequiredService<IOptions<KevOptions>>().Value;
        Assert.Equal("http://localhost:9100", options.BaseAddress);
        Assert.Equal("jaredpalmer/kev-0.8b", options.Model);
        Assert.Equal(45, options.TimeoutSeconds);
        Assert.Null(options.ApiKey);

        Assert.IsType<KevClient>(provider.GetRequiredService<IKevClient>());

        var httpClient = provider.GetRequiredService<IHttpClientFactory>().CreateClient(nameof(IKevClient));
        Assert.Equal(new Uri("http://localhost:9100/"), httpClient.BaseAddress);
        Assert.Equal(TimeSpan.FromSeconds(45), httpClient.Timeout);
    }

    [Fact]
    public void RegistrationRejectsAnUnusableBaseAddress()
    {
        using var provider = BuildProvider(
            new Dictionary<string, string?> { ["Kev:BaseAddress"] = "not-a-url" },
            StubHttpMessageHandler.Json(KevResponses.Models));

        var exception = Assert.Throws<OptionsValidationException>(
            () => provider.GetRequiredService<IOptions<KevOptions>>().Value);

        Assert.Contains("BaseAddress", string.Join(" ", exception.Failures), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ConfiguredApiKeyIsSentAsABearerHeaderAndStaysOutOfTheDiagnostics()
    {
        var handler = StubHttpMessageHandler.Json(KevResponses.Complete);
        using var provider = BuildProvider(
            new Dictionary<string, string?> { ["Kev:ApiKey"] = SentinelKey },
            handler);

        var result = await provider.GetRequiredService<IKevClient>()
            .ClassifyAsync(Subject, Body, DefaultRules.Create(), CancellationToken.None);

        Assert.True(result.IsSuccess);

        var request = Assert.Single(handler.Requests);
        Assert.NotNull(request.Authorization);
        Assert.Equal("Bearer", request.Authorization.Scheme);
        Assert.Equal(SentinelKey, request.Authorization.Parameter);

        AssertNoSecret(result);
    }

    [Fact]
    public async Task ConfigurationLevelKevApiKeyOverridesTheSectionValue()
    {
        var handler = StubHttpMessageHandler.Json(KevResponses.Complete);
        using var provider = BuildProvider(
            new Dictionary<string, string?>
            {
                // This is how the environment variable KEV_API_KEY reaches the configuration.
                [KevOptions.ApiKeyEnvironmentVariable] = SentinelKey,
                ["Kev:ApiKey"] = "value-from-the-kev-section",
            },
            handler);

        Assert.Equal(SentinelKey, provider.GetRequiredService<IOptions<KevOptions>>().Value.ApiKey);

        var result = await provider.GetRequiredService<IKevClient>()
            .ClassifyAsync(Subject, Body, DefaultRules.Create(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(SentinelKey, Assert.Single(handler.Requests).Authorization!.Parameter);
        AssertNoSecret(result);
    }

    [Fact]
    public async Task NoAuthorizationHeaderIsSentWhenNoApiKeyIsConfigured()
    {
        var handler = StubHttpMessageHandler.Json(KevResponses.Complete);
        using var provider = BuildProvider(new Dictionary<string, string?>(), handler);

        var result = await provider.GetRequiredService<IKevClient>()
            .ClassifyAsync(Subject, Body, DefaultRules.Create(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Null(Assert.Single(handler.Requests).Authorization);
    }

    [Fact]
    public async Task AServerThatEchoesTheApiKeyBackNeverLeaksItIntoTheDiagnostics()
    {
        var handler = StubHttpMessageHandler.Json(
            $"{{\"detail\":\"invalid key {SentinelKey}\"}}",
            System.Net.HttpStatusCode.Unauthorized);

        using var provider = BuildProvider(
            new Dictionary<string, string?> { ["Kev:ApiKey"] = SentinelKey },
            handler);

        var result = await provider.GetRequiredService<IKevClient>()
            .ClassifyAsync(Subject, Body, DefaultRules.Create(), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(KevErrorKind.HttpError, result.Error!.Kind);
        AssertNoSecret(result);
        Assert.DoesNotContain(SentinelKey, result.Error.TechnicalDetail, StringComparison.Ordinal);
        Assert.DoesNotContain(SentinelKey, result.Error.UserMessage, StringComparison.Ordinal);
        Assert.Contains("[REDACTED]", result.Diagnostics.ResponseBody!, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AConnectionCheckThatFailsNeverLeaksTheApiKey()
    {
        var handler = StubHttpMessageHandler.Throwing(
            () => new HttpRequestException($"handshake failed for key {SentinelKey}"));

        using var provider = BuildProvider(
            new Dictionary<string, string?> { ["Kev:ApiKey"] = SentinelKey },
            handler);

        var result = await provider.GetRequiredService<IKevClient>()
            .CheckConnectionAsync(CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(KevErrorKind.NoConnection, result.Error!.Kind);

        // The detail repeats the transport message, so the client must not build it from the key.
        Assert.DoesNotContain(SentinelKey, result.Error.UserMessage, StringComparison.Ordinal);
        Assert.DoesNotContain(SentinelKey, result.Diagnostics.Endpoint, StringComparison.Ordinal);
        Assert.Null(result.Diagnostics.RequestJson);
        Assert.Null(result.Diagnostics.ResponseBody);
    }

    private static void AssertNoSecret<T>(KevResult<T> result)
    {
        Assert.DoesNotContain(SentinelKey, result.Diagnostics.RequestJson ?? string.Empty, StringComparison.Ordinal);
        Assert.DoesNotContain(SentinelKey, result.Diagnostics.ResponseBody ?? string.Empty, StringComparison.Ordinal);
        Assert.DoesNotContain(SentinelKey, result.Diagnostics.Endpoint, StringComparison.Ordinal);
    }

    private static ServiceProvider BuildProvider(
        Dictionary<string, string?> settings,
        StubHttpMessageHandler handler)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddKevServices(configuration);

        // Replace only the transport, so the registration under test stays in charge of the
        // base address, the timeout and the Authorization header.
        services.AddHttpClient<IKevClient, KevClient>()
            .ConfigurePrimaryHttpMessageHandler(() => handler);

        return services.BuildServiceProvider(validateScopes: true);
    }
}
