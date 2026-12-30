using System.Text.Json.Nodes;

namespace ScrapGo.Core.Modules.QuickbaseEngine.Application.Abstractions;

/// <summary>
/// Quickbase record writes over HTTP, one attempt per call: the HTTP pipeline never
/// retries them. <see cref="Writes.QuickbaseRecordWriter"/> decides what may be retried.
/// </summary>
public interface IQuickbaseWriteClient
{
    /// <summary>Runs <c>POST /v1/records</c> once and returns the response as it came, success or not.</summary>
    /// <param name="mergeFieldId">
    /// The key field rows are matched on (<c>mergeFieldId</c>): 3 to update by Record ID#.
    /// Null for a plain insert.
    /// </param>
    /// <exception cref="QuickbaseApiException">No response arrived (timeout, network failure); <c>StatusCode</c> is null.</exception>
    Task<QuickbaseWriteResponse> InsertRecordsAsync(
        string tableId,
        IReadOnlyList<IReadOnlyDictionary<int, JsonNode?>> rows,
        IReadOnlyList<int> fieldsToReturn,
        CancellationToken cancellationToken,
        int? mergeFieldId = null);
}

/// <param name="RetryAfter">The <c>Retry-After</c> header, when Quickbase sent one (on 429).</param>
public sealed record QuickbaseWriteResponse(int StatusCode, string Body, TimeSpan? RetryAfter = null)
{
    public bool IsSuccess => StatusCode is >= 200 and < 300;
}
