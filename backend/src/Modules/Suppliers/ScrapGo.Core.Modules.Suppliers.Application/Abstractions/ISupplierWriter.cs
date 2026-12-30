using ScrapGo.Core.Shared.Kernel.Quickbase;

namespace ScrapGo.Core.Modules.Suppliers.Application.Abstractions;

/// <summary>
/// Writes supplier records: the Quickbase Suppliers table today (Infrastructure's
/// <c>QuickbaseSupplierWriter</c>, which holds the field ids). Performs no
/// authorization or validation; <see cref="SupplierWriteService"/> does both first,
/// and passes only validated, normalized requests.
/// </summary>
public interface ISupplierWriter
{
    /// <summary>Creates a supplier from the values given (null and omitted groups aren't written).</summary>
    /// <param name="startedAt">When the request began: the duplicate check looks for a record created since.</param>
    /// <returns>The new supplier's Record ID#.</returns>
    /// <exception cref="QuickbaseWriteException">Quickbase refused or failed the insert.</exception>
    Task<int> CreateAsync(SaveSupplierRequest request, DateTimeOffset startedAt, CancellationToken cancellationToken);

    /// <summary>
    /// Updates a supplier: the top-level fields, and every field of each group sent
    /// (null clears); groups left out are untouched.
    /// </summary>
    /// <exception cref="QuickbaseWriteException">Quickbase refused or failed the update.</exception>
    Task UpdateAsync(int recordId, SaveSupplierRequest request, CancellationToken cancellationToken);

    /// <summary>Replaces a supplier's writable Target Pricing — Progress Rail fields (null clears).</summary>
    /// <exception cref="QuickbaseWriteException">Quickbase refused or failed the update.</exception>
    Task UpdateTargetPricingProgressRailAsync(
        int recordId, SupplierTargetPricingProgressRailInput request, CancellationToken cancellationToken);
}
