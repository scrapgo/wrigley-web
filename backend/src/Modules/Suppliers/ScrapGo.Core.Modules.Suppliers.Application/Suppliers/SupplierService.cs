using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ScrapGo.Core.Modules.Suppliers.Application.Suppliers;

public enum SupplierOutcome
{
    Success,

    /// <summary>The caller holds neither <see cref="SupplierPermissions.ViewAll"/> nor <see cref="SupplierPermissions.ViewOwn"/>.</summary>
    Forbidden,

    /// <summary>No such supplier, or one outside the caller's scope: the two are indistinguishable on purpose.</summary>
    NotFound,

    /// <summary>A paging value out of range.</summary>
    InvalidRequest,

    /// <summary>A status filter value that is not a known ITS dispatch status.</summary>
    InvalidStatus,

    /// <summary>Quickbase failed and nothing cached could be served.</summary>
    SourceUnavailable,

    /// <summary>A query parameter that is out of range or unknown; the result's error names it.</summary>
    InvalidQuery,
}

public sealed record SupplierResult(SupplierOutcome Outcome, SupplierResponse? Supplier = null);

public sealed record SupplierListResult(SupplierOutcome Outcome, SupplierListResponse? Page = null);

public sealed record SupplierInStockItemsResult(SupplierOutcome Outcome, SupplierInStockItemsResponse? InStockItems = null);

public sealed record SupplierContactsResult(SupplierOutcome Outcome, SupplierContactsResponse? Contacts = null);

public sealed record SupplierCallNotesHistoryResult(
    SupplierOutcome Outcome, SupplierCallNotesHistoryResponse? CallNotesHistory = null);

public sealed record SupplierDispatchRecordsResult(
    SupplierOutcome Outcome, SupplierDispatchRecordsResponse? DispatchRecords = null);

public sealed record SupplierDashboardStatsResult(SupplierOutcome Outcome, SupplierDashboardStatsDto? Stats = null);

public sealed record SupplierConsumerDistancesResult(
    SupplierOutcome Outcome, ConsumerDistancesResponse? Distances = null, string? Error = null);

public sealed record SupplierConsumerDistanceFilterOptionsResult(
    SupplierOutcome Outcome, ConsumerDistanceFilterOptionsDto? Options = null, string? Error = null);

public sealed record SupplierTargetPricingProgressRailResult(
    SupplierOutcome Outcome, SupplierTargetPricingProgressRailResponse? TargetPricingProgressRail = null);

public sealed record SupplierYardCapabilitiesResult(
    SupplierOutcome Outcome, SupplierYardCapabilitiesResponse? YardCapabilities = null);

public sealed record SupplierOtherProspectInformationResult(
    SupplierOutcome Outcome, SupplierOtherProspectInformationResponse? OtherProspectInformation = null);

public sealed record SupplierCallProspectStatusResult(
    SupplierOutcome Outcome, SupplierCallProspectStatusResponse? CallProspectStatus = null);

/// <param name="Search">Optional name substring (case-insensitive in Quickbase).</param>
public sealed record ListSuppliersQuery(string? Search, int? Skip, int? Top);

/// <summary>
/// Supplier reads for the portal, scoped by <see cref="IUserContext.GetSupplierScopeAsync"/>
/// before any Quickbase data is touched: <see cref="SupplierPermissions.ViewAll"/>
/// sees every supplier, <see cref="SupplierPermissions.ViewOwn"/> only the
/// caller's linked Record IDs.
/// </summary>
/// <remarks>
/// A record outside the scope is <see cref="SupplierOutcome.NotFound"/>, the
/// same as one that doesn't exist, so an external user can't probe for other
/// suppliers. The list is filtered in the Quickbase query itself.
/// </remarks>
public sealed class SupplierService(
    IUserContext userContext,
    ISupplierSource source,
    TimeProvider timeProvider,
    IOptions<SupplierDashboardOptions> dashboardOptions,
    ILogger<SupplierService> logger)
{
    public const int DefaultTop = 100;

    public const int MaxTop = 1000;

    public async Task<SupplierResult> GetAsync(int recordId, CancellationToken cancellationToken)
    {
        var (outcome, found) = await ReadRecordAsync(recordId, source.FindByRecordIdAsync, cancellationToken);
        return found is { Value: { } supplier }
            ? new(outcome, new SupplierResponse(supplier, found.Freshness))
            : new(outcome);
    }

    /// <summary>The supplier's call and prospect status: last call result, objection, call back date, notes.</summary>
    public async Task<SupplierCallProspectStatusResult> GetCallProspectStatusAsync(
        int recordId, CancellationToken cancellationToken)
    {
        var (outcome, found) = await ReadRecordAsync(recordId, source.FindCallProspectStatusAsync, cancellationToken);
        return found is { Value: { } status }
            ? new(outcome, new SupplierCallProspectStatusResponse(status, found.Freshness))
            : new(outcome);
    }

    /// <summary>The supplier's yard capabilities: crusher, baler, scale, loading options and so on.</summary>
    public async Task<SupplierYardCapabilitiesResult> GetYardCapabilitiesAsync(
        int recordId, CancellationToken cancellationToken)
    {
        var (outcome, found) = await ReadRecordAsync(recordId, source.FindYardCapabilitiesAsync, cancellationToken);
        return found is { Value: { } capabilities }
            ? new(outcome, new SupplierYardCapabilitiesResponse(capabilities, found.Freshness))
            : new(outcome);
    }

    /// <summary>The supplier's Target Pricing — Progress Rail: target material, offer, freight, prices per unit, PO number.</summary>
    public async Task<SupplierTargetPricingProgressRailResult> GetTargetPricingProgressRailAsync(
        int recordId, CancellationToken cancellationToken)
    {
        var (outcome, found) = await ReadRecordAsync(recordId, source.FindTargetPricingProgressRailAsync, cancellationToken);
        return found is { Value: { } pricing }
            ? new(outcome, new SupplierTargetPricingProgressRailResponse(pricing, found.Freshness))
            : new(outcome);
    }

    /// <summary>
    /// The supplier's Other Prospect Information (Documents &amp; Other): lead source,
    /// reassignment, office, out of business, and its most recent activity.
    /// </summary>
    public async Task<SupplierOtherProspectInformationResult> GetOtherProspectInformationAsync(
        int recordId, CancellationToken cancellationToken)
    {
        var (outcome, found) = await ReadRecordAsync(recordId, source.FindOtherProspectInformationAsync, cancellationToken);
        return found is { Value: { } information }
            ? new(outcome, new SupplierOtherProspectInformationResponse(information, found.Freshness))
            : new(outcome);
    }

    /// <summary>
    /// The supplier's in-stock items. A supplier with none (or an unknown
    /// supplier id) returns an empty list, not 404: the items table can't tell
    /// the two apart.
    /// </summary>
    public async Task<SupplierInStockItemsResult> GetInStockItemsAsync(
        int recordId, CancellationToken cancellationToken)
    {
        var (outcome, found) = await ReadRecordAsync(recordId, source.ListInStockItemsAsync, cancellationToken);
        return found is { Value: { } items }
            ? new(outcome, new SupplierInStockItemsResponse(recordId, items, found.Freshness))
            : new(outcome);
    }

    /// <summary>
    /// The supplier's contacts, main contact first. A supplier with none (or an
    /// unknown supplier id) returns an empty list, not 404.
    /// </summary>
    public async Task<SupplierContactsResult> GetContactsAsync(int recordId, CancellationToken cancellationToken)
    {
        var (outcome, found) = await ReadRecordAsync(recordId, source.ListContactsAsync, cancellationToken);
        return found is { Value: { } contacts }
            ? new(outcome, new SupplierContactsResponse(recordId, contacts, found.Freshness))
            : new(outcome);
    }

    /// <summary>
    /// The supplier's call notes history, newest first. A supplier with none (or
    /// an unknown supplier id) returns an empty list, not 404.
    /// </summary>
    public async Task<SupplierCallNotesHistoryResult> GetCallNotesHistoryAsync(
        int recordId, CancellationToken cancellationToken)
    {
        var (outcome, found) = await ReadRecordAsync(recordId, source.ListCallNotesAsync, cancellationToken);
        return found is { Value: { } notes }
            ? new(outcome, new SupplierCallNotesHistoryResponse(recordId, notes, found.Freshness))
            : new(outcome);
    }

    /// <summary>
    /// The ITS dispatch records linked to the supplier (Documents &amp; Other),
    /// newest ship date first. None (or an unknown supplier id) returns an empty
    /// list, not 404.
    /// </summary>
    /// <param name="statuses">Only records with one of these statuses (exact text, e.g. "Delivered"); none for every status.</param>
    public async Task<SupplierDispatchRecordsResult> GetDispatchRecordsAsync(
        int recordId, IReadOnlyCollection<string>? statuses, CancellationToken cancellationToken)
    {
        if (DispatchStatuses.ParseFilter(statuses) is not { } filter)
        {
            return new(SupplierOutcome.InvalidStatus);
        }

        var (outcome, found) = await ReadRecordAsync(
            recordId, (id, ct) => source.ListDispatchRecordsAsync(id, filter, ct), cancellationToken);
        if (found is not { Value: { } records })
        {
            return new(outcome);
        }

        var options = dashboardOptions.Value;
        var today = Today(options.BusinessTimeZone);
        IReadOnlyList<SupplierDispatchRecordDto> classified =
        [
            .. records.Select(record => record with
            {
                PaymentStatus = SupplierPaymentService.ClassifyPayment(
                    record.Status is { } status ? DispatchStatuses.Catalog.Label(status) : null,
                    record.PaymentDate,
                    today,
                    options.EffectiveStatuses),
            }),
        ];
        return new(outcome, new SupplierDispatchRecordsResponse(recordId, classified, found.Freshness));
    }

    /// <summary>
    /// The Dashboard's stats (paid YTD, pending payment, 90-day load counts, current
    /// offer), worked out from the supplier's delivered ITS Dispatch loads. A supplier
    /// without loads gets zeros and nulls, not 404.
    /// </summary>
    /// <param name="statuses">The load statuses to count (exact text); none for <see cref="SupplierDashboardOptions.Statuses"/> (Delivered).</param>
    public async Task<SupplierDashboardStatsResult> GetDashboardStatsAsync(
        int recordId, IReadOnlyCollection<string>? statuses, CancellationToken cancellationToken)
    {
        if (DispatchStatuses.ParseFilter(statuses) is not { } filter)
        {
            return new(SupplierOutcome.InvalidStatus);
        }

        // The supplier read does the access and scope checks, and gives the target price.
        var (outcome, found) = await ReadRecordAsync(recordId, source.FindByRecordIdAsync, cancellationToken);
        if (found is not { Value: { } supplier })
        {
            return new(outcome);
        }

        var options = dashboardOptions.Value;
        try
        {
            var counted = filter.Count > 0 ? filter : options.EffectiveStatuses;
            var loads = await source.ListDeliveredLoadsAsync(recordId, counted, cancellationToken);

            foreach (var po in SupplierDashboardStats.SharedShipperPos(loads.Value))
            {
                logger.LogWarning("Supplier {RecordId} has several delivered loads with Shipper PO {ShipperPo}.", recordId, po);
            }

            var freshness = found.Freshness.FetchedAt <= loads.Freshness.FetchedAt ? found.Freshness : loads.Freshness;
            return new(SupplierOutcome.Success, SupplierDashboardStats.Compute(
                recordId,
                loads.Value,
                [.. counted],
                Today(options.BusinessTimeZone),
                supplier.TargetConsumerPrice,
                freshness,
                load => logger.LogWarning(
                    "Delivered load {LoadNumber} (record {DispatchRecordId}) of supplier {RecordId} has no Payment Amount (386); counted as 0.",
                    load.LoadNumber, load.RecordId, recordId)));
        }
        catch (SupplierSourceUnavailableException ex)
        {
            logger.LogWarning(ex, "Supplier {RecordId}'s loads could not be read from the supplier source.", recordId);
            return new(SupplierOutcome.SourceUnavailable);
        }
    }

    /// <summary>
    /// The consumers within a radius of the supplier (Consumer Distances tab), filtered,
    /// sorted and paged in memory. A known supplier without distance rows gets an empty
    /// list, not 404; an unknown one is 404 before Distances is queried.
    /// </summary>
    public async Task<SupplierConsumerDistancesResult> GetConsumerDistancesAsync(
        int recordId, ConsumerDistancesQuery query, CancellationToken cancellationToken)
    {
        var validation = ConsumerDistanceFilter.Validate(query);
        if (validation.Criteria is not { } criteria)
        {
            return new(SupplierOutcome.InvalidQuery, Error: validation.Error);
        }

        var (outcome, read) = await ReadConsumerDistancesAsync(recordId, criteria.Radius, criteria.RadiusBasis, cancellationToken);
        if (read is not { } found)
        {
            return new(outcome);
        }

        var (filteredCount, page) = ConsumerDistanceFilter.Apply(found.Set.Items, criteria);
        return new(SupplierOutcome.Success, new ConsumerDistancesResponse(
            recordId,
            found.Set.SupplierAccount ?? found.SupplierAccount,
            criteria.Radius,
            criteria.RadiusBasis,
            found.Set.Items.Count,
            filteredCount,
            criteria.Page,
            criteria.PageSize,
            page,
            found.Freshness));
    }

    /// <summary>The values the Consumer Distances filters offer, from the same radius set (and cache entry) as the list.</summary>
    public async Task<SupplierConsumerDistanceFilterOptionsResult> GetConsumerDistanceFilterOptionsAsync(
        int recordId, int? radius, string? radiusBasis, CancellationToken cancellationToken)
    {
        var (radiusMiles, basis, error) = ConsumerDistanceFilter.ValidateRadius(radius, radiusBasis);
        if (error is not null)
        {
            return new(SupplierOutcome.InvalidQuery, Error: error);
        }

        var (outcome, read) = await ReadConsumerDistancesAsync(recordId, radiusMiles, basis, cancellationToken);
        return read is { } found
            ? new(SupplierOutcome.Success, ConsumerDistanceFilter.Options(recordId, radiusMiles, basis, found.Set.Items, found.Freshness))
            : new(outcome);
    }

    /// <summary>The supplier read (access, scope, 404), then its radius set; freshness is the less fresh of the two.</summary>
    private async Task<(SupplierOutcome Outcome, (ConsumerDistanceSet Set, string? SupplierAccount, DataFreshness Freshness)? Found)>
        ReadConsumerDistancesAsync(int recordId, int radius, RadiusBasis basis, CancellationToken cancellationToken)
    {
        var (outcome, found) = await ReadRecordAsync(recordId, source.FindByRecordIdAsync, cancellationToken);
        if (found is not { Value: { } supplier })
        {
            return (outcome, null);
        }

        try
        {
            var distances = await source.ListConsumerDistancesAsync(recordId, radius, basis, cancellationToken);
            var freshness = found.Freshness.FetchedAt <= distances.Freshness.FetchedAt ? found.Freshness : distances.Freshness;
            return (SupplierOutcome.Success, (distances.Value, supplier.Account, freshness));
        }
        catch (SupplierSourceUnavailableException ex)
        {
            logger.LogWarning(ex, "Supplier {RecordId}'s consumer distances could not be read from the supplier source.", recordId);
            return (SupplierOutcome.SourceUnavailable, null);
        }
    }

    /// <summary>Today's date in <paramref name="timeZoneId"/>; UTC's when the zone is unknown.</summary>
    private DateOnly Today(string timeZoneId)
    {
        var now = timeProvider.GetUtcNow();
        if (TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var zone))
        {
            now = TimeZoneInfo.ConvertTime(now, zone);
        }
        else
        {
            logger.LogWarning("Time zone {TimeZone} is unknown; using UTC for the dashboard date.", timeZoneId);
        }

        return DateOnly.FromDateTime(now.DateTime);
    }

    /// <summary>
    /// Checks access and scope, then reads one supplier record; NotFound for a
    /// missing record or one outside the caller's scope (Quickbase isn't asked).
    /// </summary>
    private async Task<(SupplierOutcome Outcome, Sourced<T?>? Found)> ReadRecordAsync<T>(
        int recordId,
        Func<int, CancellationToken, Task<Sourced<T?>>> read,
        CancellationToken cancellationToken)
        where T : class
    {
        if (await GetScopeAsync(cancellationToken) is not { } scope)
        {
            return (SupplierOutcome.Forbidden, null);
        }

        if (recordId < 1 || !scope.Includes(recordId))
        {
            return (SupplierOutcome.NotFound, null);
        }

        try
        {
            var found = await read(recordId, cancellationToken);
            return found.Value is null ? (SupplierOutcome.NotFound, null) : (SupplierOutcome.Success, found);
        }
        catch (SupplierSourceUnavailableException ex)
        {
            logger.LogWarning(ex, "Supplier {RecordId} could not be read from the supplier source.", recordId);
            return (SupplierOutcome.SourceUnavailable, null);
        }
    }

    /// <summary>The suppliers in the caller's scope; an empty scope is an empty page, without asking Quickbase.</summary>
    public async Task<SupplierListResult> ListAsync(ListSuppliersQuery query, CancellationToken cancellationToken)
    {
        if (await GetScopeAsync(cancellationToken) is not { } scope)
        {
            return new(SupplierOutcome.Forbidden);
        }

        var skip = query.Skip ?? 0;
        var top = query.Top ?? DefaultTop;
        if (skip < 0 || top < 1 || top > MaxTop)
        {
            return new(SupplierOutcome.InvalidRequest);
        }

        if (scope.IsEmpty)
        {
            return new(SupplierOutcome.Success, new SupplierListResponse(
                [], skip, top, TotalRecords: 0, new DataFreshness("None", timeProvider.GetUtcNow())));
        }

        var search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim();

        try
        {
            var page = await source.ListAsync(search, skip, top, scope.IsAll ? null : scope.RecordIds, cancellationToken);
            return new(SupplierOutcome.Success, new SupplierListResponse(
                page.Value.Items
                    .Select(supplier => new SupplierListItemDto(
                        supplier.RecordId,
                        supplier.Account,
                        supplier.City,
                        supplier.State,
                        supplier.TotalActivities))
                    .ToArray(),
                skip,
                top,
                page.Value.TotalRecords,
                page.Freshness));
        }
        catch (SupplierSourceUnavailableException ex)
        {
            logger.LogWarning(ex, "The supplier list could not be read from the supplier source.");
            return new(SupplierOutcome.SourceUnavailable);
        }
    }

    /// <summary>
    /// Gets the caller's supplier scope if they hold at least one supplier view permission.
    /// Returns null when they have no supplier view permission at all.
    /// </summary>
    private async Task<SupplierScope?> GetScopeAsync(CancellationToken cancellationToken) =>
        await userContext.GetScopeIfPermittedAsync(cancellationToken);
}
