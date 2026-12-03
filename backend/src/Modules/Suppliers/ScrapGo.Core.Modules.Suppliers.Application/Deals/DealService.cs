using Microsoft.Extensions.Logging;
using ScrapGo.Core.Modules.Suppliers.Application.Suppliers;
using ScrapGo.Core.Shared.Kernel.Quickbase;
using ScrapGo.Core.Shared.Kernel.Security;

namespace ScrapGo.Core.Modules.Suppliers.Application.Deals;

/// <summary>
/// Reads deal opportunities. Checks the caller's permissions and supplier scope
/// before querying the source.
/// </summary>
public sealed class DealService(
    IDealSource source,
    IUserContext user,
    ILogger<DealService> logger)
{
    /// <summary>
    /// Lists deal opportunities for the caller's scope.
    /// </summary>
    public async Task<Sourced<DealPage>> ListAsync(
        IReadOnlyList<string>? statuses,
        int? supplierRecordId,
        DateOnly? dateFrom,
        DateOnly? dateTo,
        string? search,
        DateTime? since,
        int skip,
        int top,
        string? sortBy,
        string? sortDir,
        CancellationToken cancellationToken)
    {
        // Viewing deals across suppliers requires the same permission as viewing all suppliers.
        if (!await user.HasPermissionAsync(SupplierPermissions.ViewAll, cancellationToken))
        {
            return new(new DealPage([], 0), new DataFreshness("None", DateTimeOffset.UtcNow));
        }

        // Scope: if a specific supplier is requested, verify it's in scope
        if (supplierRecordId.HasValue)
        {
            if (!await user.IsSupplierInScopeAsync(supplierRecordId.Value, cancellationToken))
            {
                logger.LogWarning("User {IdentityPlatformUid} tried to access deals for supplier {SupplierRecordId} outside scope.",
                    user.IdentityPlatformUid, supplierRecordId);
                return new(new DealPage([], 0), new DataFreshness("None", DateTimeOffset.UtcNow));
            }
        }

        return await source.ListAsync(statuses, supplierRecordId, dateFrom, dateTo, search, since, skip, top, sortBy, sortDir, cancellationToken);
    }

    /// <summary>
    /// Lists opportunities for one supplier, after verifying the caller's supplier scope.
    /// </summary>
    public async Task<Sourced<DealPage>?> ListForSupplierAsync(
        int supplierRecordId,
        int skip,
        int top,
        CancellationToken cancellationToken)
    {
        if (!await user.IsSupplierInScopeAsync(supplierRecordId, cancellationToken))
        {
            return null;
        }

        return await source.ListAsync(
            null,
            supplierRecordId,
            null,
            null,
            null,
            null,
            skip,
            top,
            "DateCreated",
            "desc",
            cancellationToken,
            forceRefresh: true);
    }
}