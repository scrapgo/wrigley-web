using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ScrapGo.Core.Modules.QuickbaseEngine.Application.Writes;

/// <summary>
/// <see cref="IQuickbaseRecordWriter"/>: one Quickbase insert with the only retries
/// an insert can take safely.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>2xx: success only with created record ids and no <c>metadata.lineErrors</c>
/// (Quickbase reports a bad choice as a line error, not as a 4xx).</item>
/// <item>429: not processed, so retried after <c>Retry-After</c> (or backoff with jitter).</item>
/// <item>5xx or no response: maybe processed. The duplicate check is queried first;
/// a found record is the result, otherwise the insert is retried. No duplicate
/// check: failed at once.</item>
/// <item>Other 4xx (400 mapping bug, 401/403 token): failed at once.</item>
/// </list>
/// Values are never logged: only the table, the row count, statuses and record ids.
/// </remarks>
public sealed class QuickbaseRecordWriter(
    IQuickbaseWriteClient client,
    IQuickbaseQueryService queries,
    IUserContext userContext,
    IOptions<QuickbaseWriteOptions> options,
    ILogger<QuickbaseRecordWriter> logger) : IQuickbaseRecordWriter
{
    public async Task<QuickbaseInsertResult> InsertAsync(QuickbaseInsert insert, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(insert);
        ArgumentException.ThrowIfNullOrWhiteSpace(insert.TableId);
        if (insert.Rows.Count == 0)
        {
            throw new ArgumentException("An insert needs at least one row.", nameof(insert));
        }

        if (!userContext.IsAuthenticated || !await userContext.IsActiveUserAsync(cancellationToken))
        {
            throw new UnauthorizedAccessException("Quickbase writes require an authenticated, active user.");
        }

        var settings = options.Value;
        for (var attempt = 1; ; attempt++)
        {
            QuickbaseWriteResponse? response = null;
            QuickbaseApiException? transportFailure = null;
            try
            {
                response = await client.InsertRecordsAsync(insert.TableId, insert.Rows, insert.FieldsToReturn, cancellationToken);
            }
            catch (QuickbaseApiException ex)
            {
                transportFailure = ex;
            }

            var canRetry = attempt < settings.MaxAttempts;

            if (response is { IsSuccess: true })
            {
                return Succeeded(insert, response);
            }

            if (response is { StatusCode: 429 })
            {
                var wait = response.RetryAfter ?? Backoff(attempt, settings);
                if (!canRetry || wait > settings.MaxRetryAfter)
                {
                    throw Failed(insert, 429, $"rate limited after {attempt} attempt(s)", response.Body);
                }

                logger.LogWarning("Quickbase insert into {TableId} was rate limited (attempt {Attempt}); retrying in {Delay}.", insert.TableId, attempt, wait);
                await Task.Delay(wait, cancellationToken);
                continue;
            }

            var maybeProcessed = transportFailure is not null || response!.StatusCode >= 500;
            if (!maybeProcessed)
            {
                throw Failed(insert, response!.StatusCode, "refused", response.Body);
            }

            var status = response?.StatusCode;
            if (insert.DuplicateCheck is null)
            {
                throw Failed(insert, status, "failed and has no duplicate check, so it isn't retried", response?.Body, transportFailure);
            }

            // The first attempt may have created the record before failing: look before writing again.
            if (await FindDuplicateAsync(insert, cancellationToken) is { } found)
            {
                logger.LogWarning(
                    "Quickbase insert into {TableId} failed (status {StatusCode}) but had created record {RecordId}; using it.",
                    insert.TableId, status, found.CreatedRecordIds[0]);
                return found;
            }

            if (!canRetry)
            {
                throw Failed(insert, status, $"failed after {attempt} attempt(s)", response?.Body, transportFailure);
            }

            var delay = Backoff(attempt, settings);
            logger.LogWarning(
                transportFailure, "Quickbase insert into {TableId} failed (status {StatusCode}, attempt {Attempt}) and created nothing; retrying in {Delay}.",
                insert.TableId, status, attempt, delay);
            await Task.Delay(delay, cancellationToken);
        }
    }

    private QuickbaseInsertResult Succeeded(QuickbaseInsert insert, QuickbaseWriteResponse response)
    {
        using var document = JsonDocument.Parse(response.Body);
        var root = document.RootElement;
        var metadata = root.TryGetProperty("metadata", out var m) ? m : default;

        var lineErrors = LineErrors(metadata);
        IReadOnlyList<int> created = metadata.ValueKind == JsonValueKind.Object
            && metadata.TryGetProperty("createdRecordIds", out var ids) && ids.ValueKind == JsonValueKind.Array
                ? [.. ids.EnumerateArray().Where(id => id.TryGetInt32(out _)).Select(id => id.GetInt32())]
                : [];

        if (lineErrors.Count > 0 || created.Count < insert.Rows.Count)
        {
            throw Failed(
                insert,
                response.StatusCode,
                $"reported {lineErrors.Count} line error(s) and created {created.Count} of {insert.Rows.Count} record(s)",
                string.Join(" | ", lineErrors),
                lineErrors: lineErrors);
        }

        logger.LogInformation("Quickbase insert into {TableId} created record(s) {RecordIds}.", insert.TableId, created);
        return new QuickbaseInsertResult(created, Records(root));
    }

    private async Task<QuickbaseInsertResult?> FindDuplicateAsync(QuickbaseInsert insert, CancellationToken cancellationToken)
    {
        IReadOnlyList<int> select = insert.FieldsToReturn.Contains(3) ? insert.FieldsToReturn : [3, .. insert.FieldsToReturn];
        try
        {
            var result = await queries.QueryAsync(
                new QuickbaseQuery(insert.TableId, select, insert.DuplicateCheck, Top: insert.Rows.Count),
                forceRefresh: true,
                cancellationToken);

            // A stale-if-error answer is from before this insert: it can't tell whether the first attempt landed.
            if (result.Source == QuickbaseResultSource.StaleCache)
            {
                throw Failed(insert, null, "failed, and the duplicate check got only a cached answer", null);
            }

            using var document = JsonDocument.Parse(result.ResponseJson);
            var records = Records(document.RootElement);
            IReadOnlyList<int> ids =
            [
                .. records.Select(record => record.TryGetValue(3, out var id) && id is JsonValue value && value.TryGetValue<int>(out var number) ? number : 0)
                    .Where(id => id > 0),
            ];

            return ids.Count >= insert.Rows.Count ? new QuickbaseInsertResult(ids, records, FoundByDuplicateCheck: true) : null;
        }
        catch (QuickbaseApiException ex)
        {
            // Can't tell whether the first attempt landed: don't risk a second record.
            throw Failed(insert, ex.StatusCode, "failed, and the duplicate check couldn't run", null, ex);
        }
    }

    private static IReadOnlyList<IReadOnlyDictionary<int, JsonNode?>> Records(JsonElement root) =>
        root.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Array
            ?
            [
                .. data.EnumerateArray().Select(row => (IReadOnlyDictionary<int, JsonNode?>)row.EnumerateObject()
                    .Where(field => int.TryParse(field.Name, NumberStyles.None, CultureInfo.InvariantCulture, out _))
                    .ToDictionary(
                        field => int.Parse(field.Name, CultureInfo.InvariantCulture),
                        field => field.Value.TryGetProperty("value", out var value) && value.ValueKind != JsonValueKind.Null
                            ? JsonNode.Parse(value.GetRawText())
                            : null)),
            ]
            : [];

    /// <summary><c>metadata.lineErrors</c>: <c>{ "1": ["Incompatible value for field …"] }</c>, row number → messages.</summary>
    private static IReadOnlyList<string> LineErrors(JsonElement metadata) =>
        metadata.ValueKind == JsonValueKind.Object
        && metadata.TryGetProperty("lineErrors", out var errors) && errors.ValueKind == JsonValueKind.Object
            ?
            [
                .. errors.EnumerateObject().SelectMany(row => row.Value.ValueKind == JsonValueKind.Array
                    ? row.Value.EnumerateArray().Select(message => $"row {row.Name}: {message}")
                    : [$"row {row.Name}: {row.Value}"]),
            ]
            : [];

    private static TimeSpan Backoff(int attempt, QuickbaseWriteOptions settings)
    {
        var exponential = settings.RetryBaseDelay * Math.Pow(2, attempt - 1);
        return exponential + (exponential * Random.Shared.NextDouble() * 0.5);
    }

    private QuickbaseWriteException Failed(
        QuickbaseInsert insert,
        int? statusCode,
        string what,
        string? body,
        Exception? inner = null,
        IReadOnlyList<string>? lineErrors = null)
    {
        // Quickbase error bodies hold a message and a description, never the token.
        var detail = body is null ? "" : $": {(body.Length <= 500 ? body : string.Concat(body.AsSpan(0, 500), "…"))}";
        var exception = new QuickbaseWriteException(
            $"Quickbase insert into table '{insert.TableId}' {what} (status {statusCode?.ToString(CultureInfo.InvariantCulture) ?? "none"}){detail}",
            statusCode,
            lineErrors,
            inner);

        logger.Log(
            statusCode is 401 or 403 or 400 ? LogLevel.Error : LogLevel.Warning,
            exception,
            "Quickbase insert into {TableId} failed with status {StatusCode}.",
            insert.TableId,
            statusCode);
        return exception;
    }
}
