using System.Text.Json.Nodes;

namespace ScrapGo.Core.Shared.Kernel.Quickbase;

/// <summary>
/// Creates Quickbase records (<c>POST /v1/records</c>). Implemented by the
/// QuickbaseEngine module, like <see cref="IQuickbaseQueryService"/>, so proxy
/// modules write without referencing its projects.
/// </summary>
/// <remarks>
/// <para>
/// Inserts are not idempotent, so they are never retried blindly: a 429 (not
/// processed) is retried; a 5xx or timeout (maybe processed) is retried only after
/// <see cref="QuickbaseInsert.DuplicateCheck"/> finds no record from the first
/// attempt. Without a duplicate check, a 5xx or timeout fails at once.
/// </para>
/// <para>
/// Like the query service it is authorization-agnostic beyond the active-user
/// floor: the caller checks permissions and scope first.
/// </para>
/// </remarks>
public interface IQuickbaseRecordWriter
{
    /// <exception cref="QuickbaseWriteException">
    /// Quickbase refused the insert (4xx), reported a line error, created nothing,
    /// or kept failing.
    /// </exception>
    Task<QuickbaseInsertResult> InsertAsync(QuickbaseInsert insert, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates existing records (<c>POST /v1/records</c> merged on Record ID#, field 3).
    /// Writing the same values twice gives the same record, so a 429, 5xx or timeout is
    /// retried (up to the configured attempts). Nothing is ever created: a row whose
    /// Record ID# doesn't exist fails the update.
    /// </summary>
    /// <exception cref="QuickbaseWriteException">
    /// Quickbase refused the update (4xx), reported a line error, didn't update every
    /// row, or kept failing.
    /// </exception>
    Task<QuickbaseUpdateResult> UpdateAsync(QuickbaseUpdate update, CancellationToken cancellationToken = default);
}

/// <param name="TableId">The table to update (<c>to</c>).</param>
/// <param name="Rows">One dictionary per record: field id → value. Each must hold its Record ID# (field 3).</param>
public sealed record QuickbaseUpdate(string TableId, IReadOnlyList<IReadOnlyDictionary<int, JsonNode?>> Rows);

/// <param name="UpdatedRecordIds">Records whose values changed.</param>
/// <param name="UnchangedRecordIds">Records that already held these values.</param>
public sealed record QuickbaseUpdateResult(IReadOnlyList<int> UpdatedRecordIds, IReadOnlyList<int> UnchangedRecordIds);

/// <param name="TableId">The table to insert into (<c>to</c>).</param>
/// <param name="Rows">One dictionary per record: field id → value (a JSON value, or an array for multi-select fields).</param>
/// <param name="FieldsToReturn">Fields of the created records to return (<c>fieldsToReturn</c>).</param>
/// <param name="DuplicateCheck">
/// A where clause that finds the record this insert would create (e.g. by an
/// idempotency key written into one of its fields). It makes a 5xx or timeout safe to retry.
/// </param>
public sealed record QuickbaseInsert(
    string TableId,
    IReadOnlyList<IReadOnlyDictionary<int, JsonNode?>> Rows,
    IReadOnlyList<int> FieldsToReturn,
    string? DuplicateCheck = null);

/// <param name="CreatedRecordIds">The new records' Record ID#s.</param>
/// <param name="Records">The <see cref="QuickbaseInsert.FieldsToReturn"/> of each record: field id → value (null when empty).</param>
/// <param name="FoundByDuplicateCheck">True when an earlier attempt had already created the record (found after a 5xx or timeout).</param>
public sealed record QuickbaseInsertResult(
    IReadOnlyList<int> CreatedRecordIds,
    IReadOnlyList<IReadOnlyDictionary<int, JsonNode?>> Records,
    bool FoundByDuplicateCheck = false);

/// <summary>A Quickbase insert that failed. The message is for logs only: never show it to a supplier.</summary>
/// <param name="StatusCode">The HTTP status; null when no response arrived (timeout, network failure).</param>
/// <param name="LineErrors">Quickbase's per-row errors (e.g. an invalid choice), when it returned any.</param>
public sealed class QuickbaseWriteException(
    string message, int? statusCode = null, IReadOnlyList<string>? lineErrors = null, Exception? innerException = null)
    : Exception(message, innerException)
{
    public int? StatusCode { get; } = statusCode;

    public IReadOnlyList<string> LineErrors { get; } = lineErrors ?? [];
}
