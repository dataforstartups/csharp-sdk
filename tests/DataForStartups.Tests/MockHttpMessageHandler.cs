using System.Net;
using System.Text;

namespace DataForStartups.Tests;

internal sealed class RecordedRequest
{
    public required HttpMethod Method { get; init; }
    public required Uri RequestUri { get; init; }
    public required string? AuthorizationHeader { get; init; }
    public required string? Body { get; init; }
}

internal sealed class MockHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<RecordedRequest, int, HttpResponseMessage> _responder;
    private readonly List<RecordedRequest> _requests = [];

    public MockHttpMessageHandler(Func<RecordedRequest, int, HttpResponseMessage> responder)
    {
        _responder = responder;
    }

    public MockHttpMessageHandler(params HttpResponseMessage[] responses)
    {
        var queue = new Queue<HttpResponseMessage>(responses);
        _responder = (_, _) => queue.Count > 0
            ? queue.Dequeue()
            : throw new InvalidOperationException("No more mocked HTTP responses configured.");
    }

    public IReadOnlyList<RecordedRequest> Requests => _requests;

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var body = request.Content is null
            ? null
            : await request.Content.ReadAsStringAsync(cancellationToken);

        var recorded = new RecordedRequest
        {
            Method = request.Method,
            RequestUri = request.RequestUri!,
            AuthorizationHeader = request.Headers.Authorization?.ToString(),
            Body = body,
        };

        _requests.Add(recorded);
        return _responder(recorded, _requests.Count);
    }

    public static HttpResponseMessage JsonResponse(
        HttpStatusCode statusCode,
        string json,
        Action<HttpResponseMessage>? configure = null)
    {
        var response = new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };
        configure?.Invoke(response);
        return response;
    }

    public static HttpResponseMessage TextResponse(
        HttpStatusCode statusCode,
        string text,
        string mediaType = "text/csv",
        Action<HttpResponseMessage>? configure = null)
    {
        var response = new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(text, Encoding.UTF8, mediaType),
        };
        configure?.Invoke(response);
        return response;
    }
}
