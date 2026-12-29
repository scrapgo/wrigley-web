using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using ScrapGo.Core.Shared.Kernel.Quickbase;

namespace ScrapGo.Core.Modules.Suppliers.Application.Suppliers;

public enum SupplierWriteOutcome
{
    /// <summary>Created now (201).</summary>
    Created,

    /// <summary>The same Idempotency-Key was sent before: its first response (201).</summary>
    Replayed,

    /// <summary>Updated (200).</summary>
    Updated,

    /// <summary>The caller can't create or edit suppliers (403).</summary>
    Forbidden,

    /// <summary>No such supplier, or one outside the caller's edit scope (404).</summary>
    NotFound,

    /// <summary>Field errors (400).</summary>
    Invalid,

    /// <summary>Another create with this Idempotency-Key is still running (409).</summary>
    InProgress,

    /// <summary>The supplier couldn't be read to check it exists (502 <c>quickbase_unavailable</c>).</summary>
    SourceUnavailable,

    /// <summary>Quickbase refused or failed the write (502 <c>quickbase_write_failed</c>).</summary>
    WriteFailed,
}

public sealed record SupplierWriteResult(
    SupplierWriteOutcome Outcome,
    SupplierSavedResponse? Saved = null,
    IReadOnlyDictionary<string, string[]>? Errors = null);

public sealed record SupplierTargetPricingWriteResult(
    SupplierWriteOutcome Outcome,
    SupplierTargetPricingProgressRailSavedResponse? Saved = null,
    IReadOnlyDictionary<string, string[]>? Errors = null);

/// <summary>
/// Creates and updates suppliers in Quickbase (Suppliers table <c>bqrcgnatz</c>).
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Create needs <see cref="SupplierPermissions.EditAll"/>. Update needs
/// <see cref="SupplierPermissions.EditAll"/> (any supplier) or <see cref="SupplierPermissions.EditOwn"/>
/// (a supplier in the caller's scope; any other is 404, like reads).</item>
/// <item>Order: permission and scope (before any Quickbase call), validation, then for an
/// update a read that the supplier exists (404 otherwise), the write, and a re-read that
/// skips the cache (<see cref="ISupplierSource.RefreshAsync"/>) so later reads see the change.
/// A failed re-read doesn't fail the write: the response's supplier is null.</item>
/// <item>A create takes an optional <c>Idempotency-Key</c>, like Submit a Deal. Updates
/// don't need one: writing the same values twice gives the same record.</item>
/// <item>Concurrent updates: the last write wins (Quickbase has no version check).</item>
/// </list>
/// </remarks>
public sealed partial class SupplierWriteService(
    IUserContext userContext,
    ISupplierSource source,
    ISupplierWriter writer,
    IIdempotencyStore idempotency,
    TimeProvider timeProvider,
    ILogger<SupplierWriteService> logger)
{
    public const int MaxIdempotencyKeyLength = 100;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<SupplierWriteResult> CreateAsync(
        SaveSupplierRequest? request, string? idempotencyKey, CancellationToken cancellationToken)
    {
        if (!await userContext.HasPermissionAsync(SupplierPermissions.EditAll, cancellationToken))
        {
            return new(SupplierWriteOutcome.Forbidden);
        }

        var (supplier, errors) = SupplierWriteValidator.Validate(request);
        var key = idempotencyKey?.Trim();
        if (key is not null && !IdempotencyKeyPattern().IsMatch(key))
        {
            errors = new Dictionary<string, string[]>(errors)
            {
                ["Idempotency-Key"] = [$"Use 1 to {MaxIdempotencyKeyLength} letters, digits, '-' or '_' (a UUID works)."],
            };
            supplier = null;
        }

        if (supplier is null)
        {
            return new(SupplierWriteOutcome.Invalid, Errors: errors);
        }

        // Per caller, so one user's key can never replay another user's response.
        var claimScope = $"supplier-create:{userContext.IdentityPlatformUid ?? "unknown"}";
        if (key is not null)
        {
            var claim = await idempotency.BeginAsync(claimScope, key, cancellationToken);
            switch (claim.State)
            {
                case IdempotencyClaimState.Completed:
                    return new(SupplierWriteOutcome.Replayed, JsonSerializer.Deserialize<SupplierSavedResponse>(claim.ResponseJson!, Json));
                case IdempotencyClaimState.InProgress:
                    return new(SupplierWriteOutcome.InProgress);
            }
        }

        try
        {
            int recordId;
            try
            {
                recordId = await writer.CreateAsync(supplier, timeProvider.GetUtcNow(), cancellationToken);
            }
            catch (QuickbaseWriteException ex)
            {
                logger.LogError(ex, "A supplier couldn't be created in Quickbase (status {StatusCode}).", ex.StatusCode);
                if (key is not null)
                {
                    await idempotency.AbandonAsync(claimScope, key, CancellationToken.None);
                }

                return new(SupplierWriteOutcome.WriteFailed);
            }

            logger.LogInformation("Supplier {RecordId} was created by {User}.", recordId, userContext.IdentityPlatformUid);
            var saved = await ReReadAsync(recordId, cancellationToken);
            if (key is not null)
            {
                await idempotency.CompleteAsync(claimScope, key, JsonSerializer.Serialize(saved, Json), CancellationToken.None);
            }

            return new(SupplierWriteOutcome.Created, saved);
        }
        catch when (key is not null)
        {
            // Cancelled or unexpected: free the key so the client can retry. (A created
            // supplier isn't undone; the create's duplicate check guards a retry after a 5xx.)
            await idempotency.AbandonAsync(claimScope, key, CancellationToken.None);
            throw;
        }
    }

    public async Task<SupplierWriteResult> UpdateAsync(int recordId, SaveSupplierRequest? request, CancellationToken cancellationToken)
    {
        if (await CheckEditAccessAsync(recordId, cancellationToken) is { } denied)
        {
            return new(denied);
        }

        var (supplier, errors) = SupplierWriteValidator.Validate(request);
        if (supplier is null)
        {
            return new(SupplierWriteOutcome.Invalid, Errors: errors);
        }

        if (await CheckExistsAsync(recordId, cancellationToken) is { } missing)
        {
            return new(missing);
        }

        try
        {
            await writer.UpdateAsync(recordId, supplier, cancellationToken);
        }
        catch (QuickbaseWriteException ex)
        {
            logger.LogError(ex, "Supplier {RecordId} couldn't be updated in Quickbase (status {StatusCode}).", recordId, ex.StatusCode);
            return new(SupplierWriteOutcome.WriteFailed);
        }

        logger.LogInformation("Supplier {RecordId} was updated by {User}.", recordId, userContext.IdentityPlatformUid);
        return new(SupplierWriteOutcome.Updated, await ReReadAsync(recordId, cancellationToken));
    }

    public async Task<SupplierTargetPricingWriteResult> UpdateTargetPricingProgressRailAsync(
        int recordId, SupplierTargetPricingProgressRailInput? request, CancellationToken cancellationToken)
    {
        if (await CheckEditAccessAsync(recordId, cancellationToken) is { } denied)
        {
            return new(denied);
        }

        var (pricing, errors) = SupplierWriteValidator.Validate(request);
        if (pricing is null)
        {
            return new(SupplierWriteOutcome.Invalid, Errors: errors);
        }

        if (await CheckExistsAsync(recordId, cancellationToken) is { } missing)
        {
            return new(missing);
        }

        try
        {
            await writer.UpdateTargetPricingProgressRailAsync(recordId, pricing, cancellationToken);
        }
        catch (QuickbaseWriteException ex)
        {
            logger.LogError(
                ex, "Target pricing of supplier {RecordId} couldn't be updated in Quickbase (status {StatusCode}).", recordId, ex.StatusCode);
            return new(SupplierWriteOutcome.WriteFailed);
        }

        logger.LogInformation("Target pricing of supplier {RecordId} was updated by {User}.", recordId, userContext.IdentityPlatformUid);
        var saved = await ReReadAsync(recordId, cancellationToken);
        return new(SupplierWriteOutcome.Updated, new SupplierTargetPricingProgressRailSavedResponse(
            recordId, saved.Supplier?.TargetPricingProgressRail, saved.Freshness));
    }

    /// <summary>Null when the caller may edit <paramref name="recordId"/>; otherwise the outcome to return.</summary>
    private async Task<SupplierWriteOutcome?> CheckEditAccessAsync(int recordId, CancellationToken cancellationToken)
    {
        if (await userContext.HasPermissionAsync(SupplierPermissions.EditAll, cancellationToken))
        {
            return recordId < 1 ? SupplierWriteOutcome.NotFound : null;
        }

        if (!await userContext.HasPermissionAsync(SupplierPermissions.EditOwn, cancellationToken))
        {
            return SupplierWriteOutcome.Forbidden;
        }

        // Out of scope looks the same as missing, so an external user can't probe for other suppliers.
        return recordId >= 1 && await userContext.IsSupplierInScopeAsync(recordId, cancellationToken)
            ? null
            : SupplierWriteOutcome.NotFound;
    }

    /// <summary>Null when the supplier exists. A cached read is enough: a supplier deleted since fails the write instead.</summary>
    private async Task<SupplierWriteOutcome?> CheckExistsAsync(int recordId, CancellationToken cancellationToken)
    {
        try
        {
            return (await source.FindByRecordIdAsync(recordId, cancellationToken)).Value is null ? SupplierWriteOutcome.NotFound : null;
        }
        catch (SupplierSourceUnavailableException ex)
        {
            logger.LogWarning(ex, "Supplier {RecordId} couldn't be read before writing it.", recordId);
            return SupplierWriteOutcome.SourceUnavailable;
        }
    }

    private async Task<SupplierSavedResponse> ReReadAsync(int recordId, CancellationToken cancellationToken)
    {
        try
        {
            var refreshed = await source.RefreshAsync(recordId, cancellationToken);
            return new(recordId, refreshed.Value, refreshed.Value is null ? null : refreshed.Freshness);
        }
        catch (SupplierSourceUnavailableException ex)
        {
            logger.LogWarning(ex, "Supplier {RecordId} was saved but couldn't be re-read; reads may be stale until the cache expires.", recordId);
            return new(recordId, null, null);
        }
    }

    [GeneratedRegex("^[A-Za-z0-9_-]{1,100}$")]
    private static partial Regex IdempotencyKeyPattern();
}
