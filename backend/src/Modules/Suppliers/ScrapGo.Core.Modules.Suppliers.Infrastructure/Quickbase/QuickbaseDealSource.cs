using Microsoft.Extensions.Logging;
using ScrapGo.Core.Modules.Suppliers.Application.Deals;
using ScrapGo.Core.Shared.Kernel.Quickbase;

namespace ScrapGo.Core.Modules.Suppliers.Infrastructure.Quickbase;

/// <summary>
/// Deal opportunities from the Quickbase Deal Opportunity table, through the
/// shared <see cref="IQuickbaseQueryService"/> (cached, resilient). Never calls
/// Quickbase directly.
/// </summary>
public sealed class QuickbaseDealSource(IQuickbaseQueryService quickbase) : IDealSource
{
    public async Task<ScrapGo.Core.Modules.Suppliers.Application.Deals.Sourced<DealPage>> ListAsync(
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
        CancellationToken cancellationToken,
        bool forceRefresh = false)
    {
        var where = DealOpportunityTable.BuildFilter(statuses, supplierRecordId, dateFrom, dateTo, search, since);

        var sorts = new List<QuickbaseSort>();
        var sortField = sortBy?.ToUpperInvariant() switch
        {
            "RECORDID" => DealOpportunityTable.RecordId,
            "DATECREATED" => DealOpportunityTable.DateCreated,
            "STATUS" => DealOpportunityTable.Status,
            "TARGETPRICE" => DealOpportunityTable.TargetPrice,
            "SUPPLIERACCOUNT" => DealOpportunityTable.SupplierAccount,
            "DEALID" => DealOpportunityTable.DealId,
            _ => DealOpportunityTable.DateCreated,
        };
        sorts.Add(new QuickbaseSort(sortField, sortDir?.Equals("desc", StringComparison.OrdinalIgnoreCase) == true
            ? QuickbaseSortOrder.Descending
            : QuickbaseSortOrder.Ascending));

        var query = new QuickbaseQuery(
            DealOpportunityTable.TableId,
            DealOpportunityTable.ListFields,
            where,
            sorts,
            Skip: skip,
            Top: Math.Clamp(top, 1, DealOpportunityTable.PageSize));

        var result = await QueryAsync(query, forceRefresh, cancellationToken);

        using var document = JsonDocument.Parse(result.ResponseJson);
        var items = Rows(document)
            .Select(row => ToDealListItem(new QuickbaseRecord(row)))
            .OfType<DealListItemDto>()
            .ToList();

        var total = document.RootElement.TryGetProperty("metadata", out var metadata)
            && metadata.TryGetProperty("totalRecords", out var totalRecords)
            && totalRecords.TryGetInt32(out var count)
                ? count
                : skip + items.Count;

        return new(new DealPage(items, total), Freshness(result));
    }

    private async Task<QuickbaseQueryResult> QueryAsync(
        QuickbaseQuery query,
        bool forceRefresh,
        CancellationToken cancellationToken)
    {
        try
        {
            return await quickbase.QueryAsync(query, forceRefresh, cancellationToken);
        }
        catch (QuickbaseApiException ex)
        {
            throw new DealSourceUnavailableException($"Quickbase query on {query.TableId} failed (status {ex.StatusCode}).", ex);
        }
    }

    private static IEnumerable<JsonElement> Rows(JsonDocument document) =>
        document.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Array
            ? data.EnumerateArray()
            : [];

    private DealListItemDto? ToDealListItem(QuickbaseRecord record) =>
        record.Int(DealOpportunityTable.RecordId) is { } recordId
            ? new DealListItemDto(
                recordId,
                record.Text(DealOpportunityTable.DealId),
                record.Int(DealOpportunityTable.RelatedSupplier),
                record.Text(DealOpportunityTable.SupplierAccount),
                record.Choice(DealOpportunityTable.MaterialType) is { } mt ? string.Join(", ", mt) : null,
                record.Decimal(DealOpportunityTable.Quantity),
                record.Choice(DealOpportunityTable.Measurement),
                record.Choice(DealOpportunityTable.Preparation) is { } prep ? string.Join(", ", prep) : null,
                record.Text(DealOpportunityTable.Availability),
                record.Decimal(DealOpportunityTable.TargetPrice),
                record.Text(DealOpportunityTable.Summary),
                record.Choice(DealOpportunityTable.Status),
                record.Text(DealOpportunityTable.AgentStatus),
                record.DateTime(DealOpportunityTable.DateCreated))
            : null;

    private static ScrapGo.Core.Modules.Suppliers.Application.Suppliers.DataFreshness Freshness(QuickbaseQueryResult result) =>
        new(result.Source.ToString(), result.FetchedAt);
}