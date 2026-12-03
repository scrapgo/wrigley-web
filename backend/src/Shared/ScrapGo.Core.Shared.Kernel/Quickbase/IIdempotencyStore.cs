namespace ScrapGo.Core.Shared.Kernel.Quickbase;

/// <summary>
/// Remembers the response to a write by its client's <c>Idempotency-Key</c>, so a
/// repeated submit returns the first response instead of writing again. Shared by
/// every API instance (Postgres), unlike a memory cache.
/// </summary>
/// <remarks>
/// A key is claimed (<see cref="BeginAsync"/>) before the write and completed after
/// it, so two concurrent submits with one key can't both write. Keys expire after
/// the store's retention (24 hours by default); a claim never completed (the process
/// died) can be taken over after a few minutes.
/// </remarks>
public interface IIdempotencyStore
{
    /// <param name="scope">What the key is unique within, e.g. <c>deal:17511</c>.</param>
    Task<IdempotencyClaim> BeginAsync(string scope, string key, CancellationToken cancellationToken = default);

    /// <summary>Stores the response for the claimed key.</summary>
    Task CompleteAsync(string scope, string key, string responseJson, CancellationToken cancellationToken = default);

    /// <summary>Releases a claim whose write failed, so the client can try again with the same key.</summary>
    Task AbandonAsync(string scope, string key, CancellationToken cancellationToken = default);
}

/// <param name="ResponseJson">The stored response, for <see cref="IdempotencyClaimState.Completed"/>.</param>
public sealed record IdempotencyClaim(IdempotencyClaimState State, string? ResponseJson = null);

public enum IdempotencyClaimState
{
    /// <summary>The key is new (or expired): this caller does the write.</summary>
    Claimed,

    /// <summary>The write was done before: return <see cref="IdempotencyClaim.ResponseJson"/>.</summary>
    Completed,

    /// <summary>Another request with this key is still writing.</summary>
    InProgress,
}
