using MailClassifier.Web.Configuration;
using MailClassifier.Web.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace MailClassifier.Tests.Kev;

/// <summary>Builds a <see cref="KevClient"/> over a stub handler, the way Program.cs configures it.</summary>
internal static class KevClientFactory
{
    public const string BaseAddress = "http://127.0.0.1:8009/";

    public static KevClient Create(
        StubHttpMessageHandler handler,
        KevOptions? options = null,
        TimeSpan? timeout = null)
    {
        options ??= new KevOptions();

        var httpClient = new HttpClient(handler, disposeHandler: false)
        {
            BaseAddress = options.TryGetBaseUri(),
            Timeout = timeout ?? TimeSpan.FromSeconds(options.TimeoutSeconds),
        };

        return new KevClient(httpClient, Options.Create(options), NullLogger<KevClient>.Instance);
    }
}
