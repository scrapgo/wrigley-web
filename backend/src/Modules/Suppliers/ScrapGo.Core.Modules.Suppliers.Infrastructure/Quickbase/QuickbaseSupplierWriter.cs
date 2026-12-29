namespace ScrapGo.Core.Modules.Suppliers.Infrastructure.Quickbase;

/// <summary>
/// Writes the Quickbase Suppliers table (<c>bqrcgnatz</c>) through <see cref="IQuickbaseRecordWriter"/>
/// (retries, active-user check). Rows come from <see cref="SupplierRowBuilder"/>.
/// </summary>
public sealed class QuickbaseSupplierWriter(IQuickbaseRecordWriter writer) : ISupplierWriter
{
    /// <summary>How far before the request a record may have been created and still count as this create's (clock skew).</summary>
    private static readonly TimeSpan DuplicateWindow = TimeSpan.FromMinutes(1);

    public async Task<int> CreateAsync(SaveSupplierRequest request, DateTimeOffset startedAt, CancellationToken cancellationToken)
    {
        var result = await writer.InsertAsync(
            new QuickbaseInsert(
                SuppliersTable.TableId,
                [SupplierRowBuilder.CreateRow(request)],
                [SuppliersTable.RecordId],
                DuplicateCheck(request, startedAt)),
            cancellationToken);

        return result.CreatedRecordIds[0];
    }

    public Task UpdateAsync(int recordId, SaveSupplierRequest request, CancellationToken cancellationToken) =>
        writer.UpdateAsync(
            new QuickbaseUpdate(SuppliersTable.TableId, [SupplierRowBuilder.UpdateRow(recordId, request)]),
            cancellationToken);

    public Task UpdateTargetPricingProgressRailAsync(
        int recordId, SupplierTargetPricingProgressRailInput request, CancellationToken cancellationToken) =>
        writer.UpdateAsync(
            new QuickbaseUpdate(SuppliersTable.TableId, [SupplierRowBuilder.TargetPricingProgressRailRow(recordId, request)]),
            cancellationToken);

    /// <summary>
    /// Finds the supplier a failed attempt of this create already made (so a retry after a
    /// 5xx or timeout doesn't make a second one): same Account and street address, created
    /// since just before the request. Date Created is compared in epoch milliseconds.
    /// </summary>
    public static string DuplicateCheck(SaveSupplierRequest request, DateTimeOffset startedAt)
    {
        var since = (startedAt - DuplicateWindow).ToUnixTimeMilliseconds();
        var where = $"{{{SuppliersTable.Account}.EX.'{SuppliersTable.EscapeValue(request.Account!)}'}}" +
                    $"AND{{{SuppliersTable.DateCreated}.OAF.'{since}'}}";
        return request.StreetAddress is { } street
            ? $"{where}AND{{{SuppliersTable.StreetAddress}.EX.'{SuppliersTable.EscapeValue(street)}'}}"
            : where;
    }
}
