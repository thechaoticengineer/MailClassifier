using System.Net;
using System.Net.Http.Headers;

namespace MailClassifier.Tests.Kev;

/// <summary>One request captured by <see cref="StubHttpMessageHandler"/>.</summary>
/// <param name="Method">HTTP method of the call.</param>
/// <param name="Uri">Absolute request URI.</param>
/// <param name="Body">Request body, or null when the call had no content.</param>
/// <param name="Authorization">The Authorization header, or null when none was sent.</param>
internal sealed record CapturedRequest(
    HttpMethod Method,
    Uri Uri,
    string? Body,
    AuthenticationHeaderValue? Authorization);

/// <summary>
/// Hand written HttpMessageHandler used instead of a mocking library: it records every call and
/// answers with whatever the responder returns.
/// </summary>
internal sealed class StubHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _responder;

    private StubHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
    {
        _responder = responder;
    }

    /// <summary>Every request the handler saw, in order.</summary>
    public List<CapturedRequest> Requests { get; } = [];

    /// <summary>Answers every call with the given JSON body and status code.</summary>
    public static StubHttpMessageHandler Json(string body, HttpStatusCode statusCode = HttpStatusCode.OK) =>
        new((_, _) => Task.FromResult(new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json"),
        }));

    /// <summary>Fails every call with the given exception.</summary>
    public static StubHttpMessageHandler Throwing(Func<Exception> exceptionFactory) =>
        new((_, _) => Task.FromException<HttpResponseMessage>(exceptionFactory()));

    /// <summary>Waits until the request is cancelled, so the HttpClient timeout can elapse.</summary>
    public static StubHttpMessageHandler NeverAnswering() =>
        new(async (_, cancellationToken) =>
        {
            await Task.Delay(Timeout.Infinite, cancellationToken).ConfigureAwait(false);
            throw new InvalidOperationException("unreachable");
        });

    /// <summary>Answers with a caller supplied responder.</summary>
    public static StubHttpMessageHandler Custom(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder) => new(responder);

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var body = request.Content is null
            ? null
            : await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        Requests.Add(new CapturedRequest(request.Method, request.RequestUri!, body, request.Headers.Authorization));

        return await _responder(request, cancellationToken).ConfigureAwait(false);
    }
}
