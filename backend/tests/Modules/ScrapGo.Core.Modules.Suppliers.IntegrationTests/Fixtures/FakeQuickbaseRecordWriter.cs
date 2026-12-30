using System.Collections.Concurrent;
using System.Text.Json.Nodes;

namespace ScrapGo.Core.Modules.Suppliers.IntegrationTests.Fixtures;

/// <summary>
/// Stands in for the QuickbaseEngine's record writer: records every insert and
/// answers with what the spec set up (by default a new record id per insert, with
/// Deal ID, Supplier - Account and statuses filled in).
/// </summary>
public sealed class FakeQuickbaseRecordWriter : IQuickbaseRecordWriter
{
    private int _nextId = 5000;

    public ConcurrentQueue<QuickbaseInsert> Inserts { get; } = new();

    public ConcurrentQueue<QuickbaseUpdate> Updates { get; } = new();

    /// <summary>When set, inserts into this table throw (e.g. the inventory table).</summary>
    public string? FailTable { get; set; }

    /// <summary>The status the failure carries (e.g. 400, 502), or line errors with a 2xx.</summary>
    public QuickbaseWriteException Failure { get; set; } = new("Simulated failure.", 400);

    public IReadOnlyList<QuickbaseInsert> InsertsInto(string tableId) => [.. Inserts.Where(i => i.TableId == tableId)];

    public void Reset()
    {
        Inserts.Clear();
        Updates.Clear();
        FailTable = null;
        Failure = new("Simulated failure.", 400);
    }

    public Task<QuickbaseInsertResult> InsertAsync(QuickbaseInsert insert, CancellationToken cancellationToken = default)
    {
        Inserts.Enqueue(insert);
        if (insert.TableId == FailTable)
        {
            throw Failure;
        }

        var id = Interlocked.Increment(ref _nextId);
        var record = new Dictionary<int, JsonNode?>
        {
            [3] = id,
            [62] = "1st Class Auto Salvage-Crushed Cars WITHOUT Motors-12-02-2026",
            [35] = "1st Class Auto Salvage",
            [59] = "No Quantity Entered",
            [56] = "Open",
            [30] = insert.Rows[0].TryGetValue(30, out var status) ? status?.DeepClone() : null,
        };

        return Task.FromResult(new QuickbaseInsertResult([id], [record]));
    }

    /// <summary>Records the update; every row's Record ID# comes back as updated (or <see cref="Failure"/> for <see cref="FailTable"/>).</summary>
    public Task<QuickbaseUpdateResult> UpdateAsync(QuickbaseUpdate update, CancellationToken cancellationToken = default)
    {
        Updates.Enqueue(update);
        if (update.TableId == FailTable)
        {
            throw Failure;
        }

        return Task.FromResult(new QuickbaseUpdateResult(
            [.. update.Rows.Select(row => row[3]!.GetValue<int>())], []));
    }
}

/// <summary>An in-memory <see cref="IIdempotencyStore"/> (the Postgres one is specced in QuickbaseEngine).</summary>
public sealed class FakeIdempotencyStore : IIdempotencyStore
{
    public ConcurrentDictionary<(string Scope, string Key), string?> Entries { get; } = new();

    public Task<IdempotencyClaim> BeginAsync(string scope, string key, CancellationToken cancellationToken = default) =>
        Task.FromResult(Entries.TryAdd((scope, key), null)
            ? new IdempotencyClaim(IdempotencyClaimState.Claimed)
            : Entries[(scope, key)] is { } json
                ? new IdempotencyClaim(IdempotencyClaimState.Completed, json)
                : new IdempotencyClaim(IdempotencyClaimState.InProgress));

    public Task CompleteAsync(string scope, string key, string responseJson, CancellationToken cancellationToken = default)
    {
        Entries[(scope, key)] = responseJson;
        return Task.CompletedTask;
    }

    public Task AbandonAsync(string scope, string key, CancellationToken cancellationToken = default)
    {
        Entries.TryRemove((scope, key), out _);
        return Task.CompletedTask;
    }
}
