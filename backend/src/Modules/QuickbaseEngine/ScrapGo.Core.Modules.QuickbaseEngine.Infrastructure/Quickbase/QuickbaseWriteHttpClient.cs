using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace ScrapGo.Core.Modules.QuickbaseEngine.Infrastructure.Quickbase;

/// <summary>
/// <see cref="IQuickbaseWriteClient"/> over the Quickbase REST API: a typed client
/// on its own named <c>HttpClient</c> (<see cref="HttpClientName"/>), whose pipeline
/// has a per-attempt timeout and a circuit breaker but no retries (see the
/// Infrastructure DI extension). Retrying is <c>QuickbaseRecordWriter</c>'s call.
/// </summary>
public sealed class QuickbaseWriteHttpClient(HttpClient httpClient) : IQuickbaseWriteClient
{
    /// <summary>Name of the factory client, so tests can replace its primary handler.</summary>
    public const string HttpClientName = "QuickbaseWrite";

    public async Task<QuickbaseWriteResponse> InsertRecordsAsync(
        string tableId,
        IReadOnlyList<IReadOnlyDictionary<int, JsonNode?>> rows,
        IReadOnlyList<int> fieldsToReturn,
        CancellationToken cancellationToken,
        int? mergeFieldId = null)
    {
        // { "to": "br8c2fswd", "data": [ { "34": { "value": 17511 } } ], "fieldsToReturn": [3] }
        // An update adds "mergeFieldId": 3 and each row's "3".
        var body = new JsonObject
        {
            ["to"] = tableId,
            ["data"] = new JsonArray([.. rows.Select(Row)]),
            ["fieldsToReturn"] = new JsonArray([.. fieldsToReturn.Select(id => (JsonNode)id)]),
        };
        if (mergeFieldId is { } key)
        {
            body["mergeFieldId"] = key;
        }

        HttpResponseMessage response;
        try
        {
            response = await httpClient.PostAsJsonAsync("records", body, cancellationToken);
        }
        catch (Exception ex) when (QuickbaseHttpClient.IsTransportFailure(ex, cancellationToken))
        {
            throw new QuickbaseApiException($"Quickbase insert into table '{tableId}' got no response.", innerException: ex);
        }

        using (response)
        {
            var retryAfter = response.Headers.RetryAfter switch
            {
                { Delta: { } delta } => delta,
                { Date: { } date } => date - DateTimeOffset.UtcNow is var wait && wait > TimeSpan.Zero ? wait : TimeSpan.Zero,
                _ => (TimeSpan?)null,
            };

            return new QuickbaseWriteResponse((int)response.StatusCode, await response.Content.ReadAsStringAsync(cancellationToken), retryAfter);
        }
    }

    private static JsonNode Row(IReadOnlyDictionary<int, JsonNode?> row)
    {
        var record = new JsonObject();
        foreach (var (fieldId, value) in row.OrderBy(field => field.Key))
        {
            record[fieldId.ToString(CultureInfo.InvariantCulture)] = new JsonObject { ["value"] = value?.DeepClone() };
        }

        return record;
    }
}
