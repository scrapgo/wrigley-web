using Microsoft.Extensions.Options;
using ScrapGo.Core.Modules.QuickbaseEngine.Application.Writes;
using ScrapGo.Core.Modules.QuickbaseEngine.Domain.Writes;

namespace ScrapGo.Core.Modules.QuickbaseEngine.Infrastructure.Persistence;

/// <summary><see cref="IIdempotencyStore"/> over <c>quickbase.record_writes</c>.</summary>
public sealed class IdempotencyStore(
    QuickbaseDbContext dbContext, IOptions<QuickbaseWriteOptions> options, TimeProvider timeProvider) : IIdempotencyStore
{
    public const string ScopeKeyConstraint = "ux_record_writes_scope_idempotency_key";

    /// <summary>
    /// One <c>INSERT … ON CONFLICT DO UPDATE … WHERE</c>: a new key is claimed; an
    /// existing one only when it has expired, or its claim was never completed and has
    /// timed out. Postgres serializes concurrent claims on the unique index, so exactly
    /// one of two simultaneous submits gets the claim.
    /// </summary>
    public async Task<IdempotencyClaim> BeginAsync(string scope, string key, CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        var expiredBefore = now - options.Value.IdempotencyRetention;
        var abandonedBefore = now - options.Value.IdempotencyClaimTimeout;

        var claimed = await dbContext.Database.SqlQuery<int>($"""
            INSERT INTO quickbase.record_writes (scope, idempotency_key, status, response_json, created_at, completed_at)
            VALUES ({scope}, {key}, 'Pending', NULL, {now}, NULL)
            ON CONFLICT (scope, idempotency_key) DO UPDATE SET
                status = 'Pending', response_json = NULL, created_at = EXCLUDED.created_at, completed_at = NULL
            WHERE record_writes.created_at < {expiredBefore}
               OR (record_writes.status = 'Pending' AND record_writes.created_at < {abandonedBefore})
            RETURNING id AS "Value"
            """).ToListAsync(cancellationToken);

        if (claimed.Count > 0)
        {
            return new IdempotencyClaim(IdempotencyClaimState.Claimed);
        }

        var existing = await dbContext.RecordWrites.AsNoTracking()
            .SingleAsync(w => w.Scope == scope && w.IdempotencyKey == key, cancellationToken);
        return existing.Status == RecordWriteStatus.Completed
            ? new IdempotencyClaim(IdempotencyClaimState.Completed, existing.ResponseJson)
            : new IdempotencyClaim(IdempotencyClaimState.InProgress);
    }

    public Task CompleteAsync(string scope, string key, string responseJson, CancellationToken cancellationToken = default) =>
        dbContext.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE quickbase.record_writes
            SET status = 'Completed', response_json = CAST({responseJson} AS jsonb), completed_at = {timeProvider.GetUtcNow()}
            WHERE scope = {scope} AND idempotency_key = {key}
            """, cancellationToken);

    public Task AbandonAsync(string scope, string key, CancellationToken cancellationToken = default) =>
        dbContext.Database.ExecuteSqlInterpolatedAsync($"""
            DELETE FROM quickbase.record_writes
            WHERE scope = {scope} AND idempotency_key = {key} AND status = 'Pending'
            """, cancellationToken);
}
