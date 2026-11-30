using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;

namespace ScrapGo.Core.Modules.Suppliers.Api.Suppliers;

/// <summary>
/// The Consumer Distances query string. A malformed number, date or boolean is a model
/// binding 400 naming the parameter; ranges and names are checked by the Application.
/// </summary>
public sealed class ConsumerDistancesRequest : ConsumerDistanceRadiusRequest
{
    [FromQuery(Name = "search")]
    [Description("Contains (case-insensitive) in any column: consumer, city, state, material, UOM, PO, buy price, effective date (MM-DD-YYYY or YYYY-MM-DD).")]
    public string? Search { get; init; }

    [FromQuery(Name = "consumer")]
    [Description("Consumer account contains.")]
    public string? Consumer { get; init; }

    [FromQuery(Name = "city")]
    [Description("City contains; a comma list matches any of them.")]
    public string? City { get; init; }

    [FromQuery(Name = "state")]
    [Description("Comma list of exact states, e.g. FL,AL.")]
    public string? State { get; init; }

    [FromQuery(Name = "minHaversine")]
    [Description("Straight-line miles, at least (inclusive).")]
    public decimal? MinHaversine { get; init; }

    [FromQuery(Name = "maxHaversine")]
    [Description("Straight-line miles, at most (inclusive).")]
    public decimal? MaxHaversine { get; init; }

    [FromQuery(Name = "minDistance")]
    [Description("Road miles, at least (inclusive).")]
    public decimal? MinDistance { get; init; }

    [FromQuery(Name = "maxDistance")]
    [Description("Road miles, at most (inclusive).")]
    public decimal? MaxDistance { get; init; }

    [FromQuery(Name = "material")]
    [Description("Material contains.")]
    public string? Material { get; init; }

    [FromQuery(Name = "minBuyPrice")]
    [Description("Any price at least this (inclusive). Consumers without a price are left out.")]
    public decimal? MinBuyPrice { get; init; }

    [FromQuery(Name = "maxBuyPrice")]
    [Description("Any price at most this (inclusive). Consumers without a price are left out.")]
    public decimal? MaxBuyPrice { get; init; }

    [FromQuery(Name = "uom")]
    [Description("Comma list of exact units of measure (any price), e.g. NT.")]
    public string? Uom { get; init; }

    [FromQuery(Name = "effectiveFrom")]
    [Description("Any price effective on or after this date (YYYY-MM-DD).")]
    public DateOnly? EffectiveFrom { get; init; }

    [FromQuery(Name = "effectiveTo")]
    [Description("Any price effective on or before this date (YYYY-MM-DD).")]
    public DateOnly? EffectiveTo { get; init; }

    [FromQuery(Name = "po")]
    [Description("Any price's purchase order contains.")]
    public string? Po { get; init; }

    [FromQuery(Name = "hasPrice")]
    [Description("true: only consumers with a price; false: only those without; omit for both.")]
    public bool? HasPrice { get; init; }

    [FromQuery(Name = "sortBy")]
    [Description("The column to sort by; haversineMiles by default. Empty values sort last in both directions.")]
    [OpenApiAllowedValues(typeof(ConsumerDistanceSortFieldValues))]
    public string? SortBy { get; init; }

    [FromQuery(Name = "sortDir")]
    [Description("asc (default) or desc.")]
    [OpenApiAllowedValues(typeof(ConsumerDistanceSortDirectionValues))]
    public string? SortDir { get; init; }

    [FromQuery(Name = "page")]
    [Description("1 or more; default 1.")]
    public int? Page { get; init; }

    [FromQuery(Name = "pageSize")]
    [Description("1 to 500; default 50.")]
    public int? PageSize { get; init; }

    public ConsumerDistancesQuery ToQuery() => new(
        Search, Consumer, City, State, MinHaversine, MaxHaversine, MinDistance, MaxDistance, Material,
        MinBuyPrice, MaxBuyPrice, Uom, EffectiveFrom, EffectiveTo, Po, HasPrice, SortBy, SortDir, Page, PageSize,
        Radius, RadiusBasis);
}

/// <summary>The radius parameters, shared by the list and its filter options.</summary>
public class ConsumerDistanceRadiusRequest
{
    [FromQuery(Name = "radius")]
    [Description("Miles, 1 to 3000; default 500.")]
    public int? Radius { get; init; }

    [FromQuery(Name = "radiusBasis")]
    [Description("haversine (straight-line, field 66; default) or route (road miles, field 30). Drives the radius and the default sort.")]
    [OpenApiAllowedValues(typeof(RadiusBasisValues))]
    public string? RadiusBasis { get; init; }
}
