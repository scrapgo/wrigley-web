using ScrapGo.Core.Modules.Suppliers.Application.Suppliers;
using ScrapGo.Core.Shared.Kernel.Security;

namespace ScrapGo.Core.Modules.Suppliers.Application.Suppliers;

/// <summary>
/// Shared scope-checking helpers for the Suppliers module. Avoids duplicating
/// permission + scope logic across services (SupplierService, DealService, etc.).
/// </summary>
public static class SupplierScopeExtensions
{
    /// <summary>
    /// Returns the caller's supplier scope if they hold at least one supplier view permission.
    /// Returns null when they have no supplier view permission at all.
    /// </summary>
    public static async Task<SupplierScope?> GetScopeIfPermittedAsync(
        this IUserContext user,
        CancellationToken cancellationToken)
    {
        if (!await user.HasPermissionAsync(SupplierPermissions.ViewAll, cancellationToken)
            && !await user.HasPermissionAsync(SupplierPermissions.ViewOwn, cancellationToken))
        {
            return null;
        }

        return await user.GetSupplierScopeAsync(cancellationToken);
    }

    /// <summary>
    /// Verifies that a specific supplier record ID is within the caller's scope.
    /// Returns true if permitted; false if out of scope or no supplier permission.
    /// </summary>
    public static async Task<bool> IsSupplierInScopeAsync(
        this IUserContext user,
        int supplierRecordId,
        CancellationToken cancellationToken)
    {
        var scope = await GetScopeIfPermittedAsync(user, cancellationToken);
        return scope?.Includes(supplierRecordId) ?? false;
    }

    /// <summary>
    /// Verifies that a specific supplier record ID is within the caller's scope.
    /// Throws if out of scope or no supplier permission (for use in services that want to fail fast).
    /// </summary>
    public static async Task EnsureSupplierInScopeAsync(
        this IUserContext user,
        int supplierRecordId,
        CancellationToken cancellationToken)
    {
        if (!await IsSupplierInScopeAsync(user, supplierRecordId, cancellationToken))
        {
            throw new SupplierOutOfScopeException(supplierRecordId);
        }
    }
}

/// <summary>
/// Thrown when a caller attempts to access a supplier outside their permitted scope.
/// </summary>
public sealed class SupplierOutOfScopeException(int supplierRecordId)
    : Exception($"Supplier {supplierRecordId} is outside the caller's permitted scope.")
{
    public int SupplierRecordId { get; } = supplierRecordId;
}