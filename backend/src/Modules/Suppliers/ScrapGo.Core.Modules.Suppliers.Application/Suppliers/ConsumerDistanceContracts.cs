using System.Text.Json.Serialization;

namespace ScrapGo.Core.Modules.Suppliers.Application.Suppliers;

/// <summary>Which distance the radius and the default sort use.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<RadiusBasis>))]
public enum RadiusBasis
{
    /// <summary>Straight-line miles, Distances field 66 (the default).</summary>
    [JsonStringEnumMemberName("haversine")]
    Haversine,

    /// <summary>Road miles, Distances field 30.</summary>
    [JsonStringEnumMemberName("route")]
    Route,
}

/// <summary>
/// One Consumer Price Sheet record of a consumer for the supplier's target material
/// (Distances fields 77, 78, 71, 75 zipped by position). Null means empty or unreadable.
/// </summary>
public sealed record ConsumerDistancePriceDto(decimal? BuyPrice, string? Uom, DateOnly? EffectiveDate, string? Po);

/// <summary>
/// One consumer near a supplier (Quickbase Distances table <c>brxnbvefa</c>, one row
/// per supplier–consumer pair). Null means empty in Quickbase.
/// </summary>
/// <param name="DistanceRecordId">Field 3, the Distances row's Record ID#.</param>
/// <param name="RelatedConsumer">Field 10, the consumer's Record ID#.</param>
/// <param name="ConsumerAccount">Field 11, "Consumer - Account".</param>
/// <param name="City">Field 42, "Consumer - City".</param>
/// <param name="State">Field 32, "Consumer - State".</param>
/// <param name="HaversineMiles">Field 66, straight-line miles.</param>
/// <param name="DistanceMiles">Field 30, road miles.</param>
/// <param name="Material">Field 74, the supplier's target material (the same on every row of a supplier).</param>
/// <param name="BuyPrice">The newest price's buy price (<c>prices[0]</c>); null without prices.</param>
/// <param name="Uom">The newest price's unit of measure.</param>
/// <param name="EffectiveDate">The newest price's effective date.</param>
/// <param name="Po">The newest price's purchase order.</param>
/// <param name="Prices">Every price, newest effective date first; empty when the consumer has none.</param>
public sealed record ConsumerDistanceDto(
    int DistanceRecordId,
    int? RelatedConsumer,
    string? ConsumerAccount,
    string? City,
    string? State,
    decimal? HaversineMiles,
    decimal? DistanceMiles,
    string? Material,
    decimal? BuyPrice,
    string? Uom,
    DateOnly? EffectiveDate,
    string? Po,
    IReadOnlyList<ConsumerDistancePriceDto> Prices);

/// <summary>Every consumer within a supplier's radius, as read from Quickbase (before user filters).</summary>
/// <param name="SupplierAccount">Field 9, "Supplier - Account", from the first row; null without rows.</param>
public sealed record ConsumerDistanceSet(string? SupplierAccount, IReadOnlyList<ConsumerDistanceDto> Items);

/// <param name="TotalConsumers">Every consumer within the radius, before the filters (the "N total consumers" badge).</param>
/// <param name="FilteredCount">The consumers matching the filters, across every page.</param>
/// <param name="Items">This page of the matching consumers.</param>
/// <param name="Freshness">The less fresh of the two reads (supplier and distances).</param>
public sealed record ConsumerDistancesResponse(
    int RelatedSupplierId,
    string? SupplierAccount,
    int RadiusMiles,
    RadiusBasis RadiusBasis,
    int TotalConsumers,
    int FilteredCount,
    int Page,
    int PageSize,
    IReadOnlyList<ConsumerDistanceDto> Items,
    DataFreshness Freshness);

public sealed record NumberRange(decimal Min, decimal Max);

public sealed record DateRange(DateOnly Min, DateOnly Max);

/// <summary>
/// The values in a supplier's radius set, for the filter dropdowns and range sliders.
/// Lists are distinct and sorted; a range is null when no row has a value.
/// </summary>
public sealed record ConsumerDistanceFilterOptionsDto(
    int RelatedSupplierId,
    int RadiusMiles,
    RadiusBasis RadiusBasis,
    IReadOnlyList<string> States,
    IReadOnlyList<string> Cities,
    IReadOnlyList<string> Materials,
    IReadOnlyList<string> Uoms,
    IReadOnlyList<string> Pos,
    NumberRange? HaversineMiles,
    NumberRange? DistanceMiles,
    NumberRange? BuyPrice,
    DateRange? EffectiveDate,
    int WithPriceCount,
    int WithoutPriceCount,
    DataFreshness Freshness);

/// <summary>
/// The Consumer Distances request, as sent. Every value is optional;
/// <see cref="ConsumerDistanceFilter.Validate"/> applies the defaults and checks it.
/// </summary>
/// <param name="Search">Contains, in any column (dates as MM-DD-YYYY or YYYY-MM-DD).</param>
/// <param name="City">Contains; a comma list matches any of them.</param>
/// <param name="State">A comma list of exact states.</param>
/// <param name="Uom">A comma list of exact units of measure, matched against any price.</param>
/// <param name="SortBy">One of <see cref="ConsumerDistanceFilter.SortFields"/>; haversineMiles by default.</param>
/// <param name="SortDir"><c>asc</c> (default) or <c>desc</c>.</param>
/// <param name="RadiusBasis"><c>haversine</c> (default) or <c>route</c>.</param>
public sealed record ConsumerDistancesQuery(
    string? Search = null,
    string? Consumer = null,
    string? City = null,
    string? State = null,
    decimal? MinHaversine = null,
    decimal? MaxHaversine = null,
    decimal? MinDistance = null,
    decimal? MaxDistance = null,
    string? Material = null,
    decimal? MinBuyPrice = null,
    decimal? MaxBuyPrice = null,
    string? Uom = null,
    DateOnly? EffectiveFrom = null,
    DateOnly? EffectiveTo = null,
    string? Po = null,
    bool? HasPrice = null,
    string? SortBy = null,
    string? SortDir = null,
    int? Page = null,
    int? PageSize = null,
    int? Radius = null,
    string? RadiusBasis = null);
