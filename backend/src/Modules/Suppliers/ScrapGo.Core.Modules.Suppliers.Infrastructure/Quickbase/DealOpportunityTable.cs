namespace ScrapGo.Core.Modules.Suppliers.Infrastructure.Quickbase;

/// <summary>
/// The Quickbase Deal Opportunity table (<c>br8c2fswd</c>): deal submissions
/// from suppliers, linked to a supplier by field 34.
/// </summary>
public static class DealOpportunityTable
{
    public const string TableId = "br8c2fswd";

    public const int RecordId = 3;
    public const int DealId = 62; // formula
    public const int RelatedSupplier = 34; // numeric, the supplier's Record ID#
    public const int SupplierAccount = 35; // lookup from field 34
    public const int MaterialType = 22; // multitext
    public const int Quantity = 25; // numeric
    public const int Measurement = 23; // text-multiple-choice: NT, GT, MT, LBS, Pieces
    public const int Preparation = 24; // multitext (choices from bqrcjbwma field 7)
    public const int Availability = 9; // text: "Ready to ship by MM/DD/YYYY"
    public const int TargetPrice = 31; // currency
    public const int Summary = 17; // text: "Portal: Crushed Cars w/o Motors · 20 NT · Crushed / Flattened · ready 12/15/2026 · ask $195.00/NT"
    public const int Description = 16; // text, append-only
    public const int Status = 30; // text-multiple-choice
    public const int AgentStatus = 59; // formula: "Good Deal", etc.
    public const int AssignedTo = 7; // user
    public const int DateAssigned = 13; // timestamp
    public const int DateCreated = 1; // Quickbase built-in

    public const int PageSize = 1000;

    /// <summary>
    /// Fields for the deal list query.
    /// </summary>
    public static readonly IReadOnlyList<int> ListFields =
    [
        RecordId, DealId, RelatedSupplier, SupplierAccount, MaterialType, Quantity, Measurement,
        Preparation, Availability, TargetPrice, Summary, Status, AgentStatus, DateCreated
    ];

    /// <summary>
    /// <c>{34.EX.'17511'}</c>: every deal linked to this supplier.
    /// </summary>
    public static string BySupplier(int supplierRecordId) => $"{{{RelatedSupplier}.EX.'{supplierRecordId}'}}";

    /// <summary>
    /// All deals, optionally filtered by status, supplier, date range, and search text.
    /// </summary>
    public static string BuildFilter(
        IReadOnlyList<string>? statuses = null,
        int? supplierRecordId = null,
        DateOnly? dateFrom = null,
        DateOnly? dateTo = null,
        string? search = null,
        DateTime? since = null)
    {
        var parts = new List<string>();

        if (supplierRecordId.HasValue)
        {
            parts.Add(BySupplier(supplierRecordId.Value));
        }

        if (statuses is { Count: > 0 })
        {
            var statusParts = statuses.Select(status => $"{{{Status}.EX.'{status.Replace("'", "\\'", StringComparison.Ordinal)}'}}").ToList();
            parts.Add(statusParts.Count == 1 ? statusParts[0] : $"({string.Join("OR", statusParts)})");
        }

        if (dateFrom.HasValue)
        {
            parts.Add($"{{{DateCreated}.GTE.'{dateFrom:yyyy-MM-dd}'}}");
        }

        if (dateTo.HasValue)
        {
            parts.Add($"{{{DateCreated}.LTE.'{dateTo:yyyy-MM-dd}'}}");
        }

        if (since.HasValue)
        {
            // Quickbase timestamp format: yyyy-MM-dd HH:mm:ss
            parts.Add($"{{{DateCreated}.GTE.'{since.Value:yyyy-MM-dd HH:mm:ss}'}}");
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            // Escape single quotes for Quickbase
            var escaped = search.Replace("'", "\\'", StringComparison.Ordinal);
            // Search across DealId, SupplierAccount, MaterialType, Summary, Status
            var searchParts = new[]
            {
                $"{{{DealId}.CT.'{escaped}'}}",
                $"{{{SupplierAccount}.CT.'{escaped}'}}",
                $"{{{MaterialType}.CT.'{escaped}'}}",
                $"{{{Summary}.CT.'{escaped}'}}",
                $"{{{Status}.CT.'{escaped}'}}"
            };
            parts.Add($"({string.Join("OR", searchParts)})");
        }

        return parts.Count == 0 ? "" : string.Join("AND", parts);
    }
}