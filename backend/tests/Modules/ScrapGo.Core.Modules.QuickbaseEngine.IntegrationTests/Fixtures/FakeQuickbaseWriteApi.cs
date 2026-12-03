using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Text;

namespace ScrapGo.Core.Modules.QuickbaseEngine.IntegrationTests.Fixtures;

/// <summary>
/// Stands in for <c>POST https://api.quickbase.com/v1/records</c>: answers each call
/// with the next scripted response (then a default success), and records the requests.
/// </summary>
public sealed class FakeQuickbaseWriteApi
{
    private readonly ConcurrentQueue<Func<HttpResponseMessage>> _script = new();

    public ConcurrentQueue<RecordedRequest> Requests { get; } = new();

    public static string Created(int recordId) =>
        $$$"""{"data":[{"3":{"value":{{{recordId}}}},"62":{"value":"Deal-{{{recordId}}}"}}],"metadata":{"createdRecordIds":[{{{recordId}}}],"lineErrors":{},"totalNumberOfRecordsProcessed":1,"unchangedRecordIds":[],"updatedRecordIds":[]}}""";

    /// <summary>Scripts the next responses, in order.</summary>
    public void Then(HttpStatusCode status, string body = """{"message":"Simulated","description":"Simulated failure"}""", TimeSpan? retryAfter = null) =>
        _script.Enqueue(() =>
        {
            var response = new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
            if (retryAfter is { } delay)
            {
                response.Headers.RetryAfter = new RetryConditionHeaderValue(delay);
            }

            return response;
        });

    /// <summary>The next call gets no response (a network failure).</summary>
    public void ThenNoResponse() => _script.Enqueue(() => throw new HttpRequestException("Simulated network failure."));

    public void Reset()
    {
        _script.Clear();
        Requests.Clear();
    }

    public HttpMessageHandler CreateHandler() => new Handler(this);

    private sealed class Handler(FakeQuickbaseWriteApi api) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            api.Requests.Enqueue(new RecordedRequest(
                request.Method,
                request.RequestUri!,
                request.Headers.ToDictionary(h => h.Key, h => string.Join(",", h.Value), StringComparer.OrdinalIgnoreCase),
                request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken)));

            return api._script.TryDequeue(out var next)
                ? next()
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Created(900 + api.Requests.Count), Encoding.UTF8, "application/json") };
        }
    }
}
