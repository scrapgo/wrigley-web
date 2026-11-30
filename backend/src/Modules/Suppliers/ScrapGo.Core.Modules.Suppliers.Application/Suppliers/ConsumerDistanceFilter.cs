using System.Globalization;

namespace ScrapGo.Core.Modules.Suppliers.Application.Suppliers;

/// <summary>A checked <see cref="ConsumerDistancesQuery"/>, with its defaults applied and its lists split.</summary>
public sealed record ConsumerDistanceCriteria(
    string? Search,
    string? Consumer,
    IReadOnlyList<string> Cities,
    IReadOnlyList<string> States,
    decimal? MinHaversine,
    decimal? MaxHaversine,
    decimal? MinDistance,
    decimal? MaxDistance,
    string? Material,
    decimal? MinBuyPrice,
    decimal? MaxBuyPrice,
    IReadOnlyList<string> Uoms,
    DateOnly? EffectiveFrom,
    DateOnly? EffectiveTo,
    string? Po,
    bool? HasPrice,
    string SortBy,
    bool Descending,
    int Page,
    int PageSize,
    int Radius,
    RadiusBasis RadiusBasis);

/// <summary>Either the checked criteria or the problem, naming the parameter.</summary>
public sealed record ConsumerDistanceValidation(ConsumerDistanceCriteria? Criteria, string? Error);

/// <summary>
/// Filters, sorts and pages a supplier's radius set in memory (it is small, about 70
/// rows), and lists the values the filter dropdowns offer. Pure.
/// </summary>
public static class ConsumerDistanceFilter
{
    public const int DefaultRadius = 500;
    public const int MaxRadius = 3000;
    public const int DefaultPageSize = 50;
    public const int MaxPageSize = 500;

    public const string ConsumerAccount = "consumerAccount";
    public const string City = "city";
    public const string State = "state";
    public const string HaversineMiles = "haversineMiles";
    public const string DistanceMiles = "distanceMiles";
    public const string Material = "material";
    public const string BuyPrice = "buyPrice";
    public const string Uom = "uom";
    public const string EffectiveDate = "effectiveDate";
    public const string Po = "po";

    /// <summary>The <c>sortBy</c> values (the columns).</summary>
    public static readonly IReadOnlyList<string> SortFields =
        [ConsumerAccount, City, State, HaversineMiles, DistanceMiles, Material, BuyPrice, Uom, EffectiveDate, Po];

    public static readonly IReadOnlyList<string> SortDirections = ["asc", "desc"];

    public static readonly IReadOnlyList<string> RadiusBases = ["haversine", "route"];

    private static readonly StringComparer IgnoreCase = StringComparer.OrdinalIgnoreCase;

    public static ConsumerDistanceValidation Validate(ConsumerDistancesQuery query)
    {
        var (radius, basis, radiusError) = ValidateRadius(query.Radius, query.RadiusBasis);
        if (radiusError is not null)
        {
            return new(null, radiusError);
        }

        var page = query.Page ?? 1;
        var pageSize = query.PageSize ?? DefaultPageSize;
        var sortBy = Trimmed(query.SortBy) ?? HaversineMiles;
        var sortDir = Trimmed(query.SortDir) ?? "asc";

        var error = page < 1 ? "page must be 1 or more."
            : pageSize is < 1 or > MaxPageSize ? $"pageSize must be 1 to {MaxPageSize}."
            : SortFields.FirstOrDefault(field => IgnoreCase.Equals(field, sortBy)) is null ? $"sortBy must be one of {string.Join(", ", SortFields)}."
            : !SortDirections.Contains(sortDir, IgnoreCase) ? "sortDir must be asc or desc."
            : Reversed(query.MinHaversine, query.MaxHaversine) ? "minHaversine must not be more than maxHaversine."
            : Reversed(query.MinDistance, query.MaxDistance) ? "minDistance must not be more than maxDistance."
            : Reversed(query.MinBuyPrice, query.MaxBuyPrice) ? "minBuyPrice must not be more than maxBuyPrice."
            : query is { EffectiveFrom: { } from, EffectiveTo: { } to } && from > to ? "effectiveFrom must not be after effectiveTo."
            : null;
        if (error is not null)
        {
            return new(null, error);
        }

        return new(new ConsumerDistanceCriteria(
            Trimmed(query.Search),
            Trimmed(query.Consumer),
            List(query.City),
            List(query.State),
            query.MinHaversine,
            query.MaxHaversine,
            query.MinDistance,
            query.MaxDistance,
            Trimmed(query.Material),
            query.MinBuyPrice,
            query.MaxBuyPrice,
            List(query.Uom),
            query.EffectiveFrom,
            query.EffectiveTo,
            Trimmed(query.Po),
            query.HasPrice,
            SortFields.First(field => IgnoreCase.Equals(field, sortBy)),
            IgnoreCase.Equals(sortDir, "desc"),
            page,
            pageSize,
            radius,
            basis), null);
    }

    /// <summary>Checks <c>radius</c> (1 to 3000, default 500) and <c>radiusBasis</c> (default haversine).</summary>
    public static (int Radius, RadiusBasis Basis, string? Error) ValidateRadius(int? radius, string? radiusBasis)
    {
        var basis = Trimmed(radiusBasis);
        return radius is < 1 or > MaxRadius ? (0, default, $"radius must be 1 to {MaxRadius} miles.")
            : basis is not null && !RadiusBases.Contains(basis, IgnoreCase) ? (0, default, "radiusBasis must be haversine or route.")
            : (radius ?? DefaultRadius, ParseBasis(basis), null);
    }

    /// <returns>The matching rows (every page) and this page of them, sorted.</returns>
    public static (int FilteredCount, IReadOnlyList<ConsumerDistanceDto> Page) Apply(
        IReadOnlyList<ConsumerDistanceDto> rows, ConsumerDistanceCriteria criteria)
    {
        var filtered = rows.Where(row => Matches(row, criteria)).ToList();
        filtered.Sort(Comparison(criteria.SortBy, criteria.Descending));

        return (filtered.Count, [.. filtered.Skip((criteria.Page - 1) * criteria.PageSize).Take(criteria.PageSize)]);
    }

    public static bool Matches(ConsumerDistanceDto row, ConsumerDistanceCriteria c)
    {
        var prices = row.Prices;
        return (c.Search is null || SearchText(row).Any(text => Contains(text, c.Search)))
            && (c.Consumer is null || Contains(row.ConsumerAccount, c.Consumer))
            && (c.Cities.Count == 0 || c.Cities.Any(city => Contains(row.City, city)))
            && (c.States.Count == 0 || (row.State is { } state && c.States.Contains(state.Trim(), IgnoreCase)))
            && InRange(row.HaversineMiles, c.MinHaversine, c.MaxHaversine)
            && InRange(row.DistanceMiles, c.MinDistance, c.MaxDistance)
            && (c.Material is null || Contains(row.Material, c.Material))
            && (c.MinBuyPrice is null && c.MaxBuyPrice is null
                || prices.Any(price => price.BuyPrice is { } buy && InRange(buy, c.MinBuyPrice, c.MaxBuyPrice)))
            && (c.Uoms.Count == 0 || prices.Any(price => price.Uom is { } uom && c.Uoms.Contains(uom, IgnoreCase)))
            && (c.EffectiveFrom is null && c.EffectiveTo is null
                || prices.Any(price => price.EffectiveDate is { } date
                    && (c.EffectiveFrom is not { } from || date >= from)
                    && (c.EffectiveTo is not { } to || date <= to)))
            && (c.Po is null || prices.Any(price => Contains(price.Po, c.Po)))
            && (c.HasPrice is not { } hasPrice || prices.Count > 0 == hasPrice);
    }

    /// <summary>The values in the radius set, for the filter dropdowns and range sliders.</summary>
    public static ConsumerDistanceFilterOptionsDto Options(
        int supplierRecordId, int radius, RadiusBasis basis, IReadOnlyList<ConsumerDistanceDto> rows, DataFreshness freshness)
    {
        var prices = rows.SelectMany(row => row.Prices).ToList();
        var withPrice = rows.Count(row => row.Prices.Count > 0);

        return new ConsumerDistanceFilterOptionsDto(
            supplierRecordId,
            radius,
            basis,
            Distinct(rows.Select(row => row.State)),
            Distinct(rows.Select(row => row.City)),
            Distinct(rows.Select(row => row.Material)),
            Distinct(prices.Select(price => price.Uom)),
            Distinct(prices.Select(price => price.Po)),
            Range(rows.Select(row => row.HaversineMiles)),
            Range(rows.Select(row => row.DistanceMiles)),
            Range(prices.Select(price => price.BuyPrice)),
            prices.Select(price => price.EffectiveDate).OfType<DateOnly>().ToList() is { Count: > 0 } dates
                ? new DateRange(dates.Min(), dates.Max())
                : null,
            withPrice,
            rows.Count - withPrice,
            freshness);
    }

    /// <summary>Sorts by one column, nulls last in both directions; ties by haversine miles, then record id.</summary>
    public static Comparison<ConsumerDistanceDto> Comparison(string sortBy, bool descending)
    {
        Func<ConsumerDistanceDto, ConsumerDistanceDto, int> primary = sortBy switch
        {
            ConsumerAccount => (a, b) => CompareText(a.ConsumerAccount, b.ConsumerAccount, descending),
            City => (a, b) => CompareText(a.City, b.City, descending),
            State => (a, b) => CompareText(a.State, b.State, descending),
            DistanceMiles => (a, b) => CompareValue(a.DistanceMiles, b.DistanceMiles, descending),
            Material => (a, b) => CompareText(a.Material, b.Material, descending),
            BuyPrice => (a, b) => CompareValue(a.BuyPrice, b.BuyPrice, descending),
            Uom => (a, b) => CompareText(a.Uom, b.Uom, descending),
            EffectiveDate => (a, b) => CompareValue(a.EffectiveDate, b.EffectiveDate, descending),
            Po => (a, b) => CompareText(a.Po, b.Po, descending),
            _ => (a, b) => CompareValue(a.HaversineMiles, b.HaversineMiles, descending),
        };

        return (a, b) =>
        {
            var order = primary(a, b);
            if (order == 0)
            {
                order = CompareValue(a.HaversineMiles, b.HaversineMiles, descending: false);
            }

            return order != 0 ? order : a.DistanceRecordId.CompareTo(b.DistanceRecordId);
        };
    }

    private static int CompareValue<T>(T? a, T? b, bool descending)
        where T : struct, IComparable<T> => (a, b) switch
        {
            (null, null) => 0,
            (null, _) => 1,
            (_, null) => -1,
            ({ } x, { } y) => descending ? y.CompareTo(x) : x.CompareTo(y),
        };

    private static int CompareText(string? a, string? b, bool descending) => (a, b) switch
    {
        (null, null) => 0,
        (null, _) => 1,
        (_, null) => -1,
        _ => descending ? IgnoreCase.Compare(b, a) : IgnoreCase.Compare(a, b),
    };

    private static IEnumerable<string?> SearchText(ConsumerDistanceDto row)
    {
        yield return row.ConsumerAccount;
        yield return row.City;
        yield return row.State;
        yield return row.Material;

        foreach (var price in row.Prices)
        {
            yield return price.Uom;
            yield return price.Po;
            yield return price.BuyPrice?.ToString("0.00", CultureInfo.InvariantCulture);
            yield return price.EffectiveDate?.ToString("MM-dd-yyyy", CultureInfo.InvariantCulture);
            yield return price.EffectiveDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }
    }

    private static bool Contains(string? text, string value) =>
        text is not null && text.Contains(value, StringComparison.OrdinalIgnoreCase);

    private static bool InRange(decimal? value, decimal? min, decimal? max) =>
        min is null && max is null
        || value is { } v && (min is not { } low || v >= low) && (max is not { } high || v <= high);

    private static bool Reversed(decimal? min, decimal? max) => min is { } low && max is { } high && low > high;

    private static RadiusBasis ParseBasis(string? basis) =>
        IgnoreCase.Equals(basis?.Trim(), "route") ? RadiusBasis.Route : RadiusBasis.Haversine;

    private static string? Trimmed(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private static IReadOnlyList<string> List(string? text) =>
        text is null ? [] : [.. text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];

    private static IReadOnlyList<string> Distinct(IEnumerable<string?> values) =>
    [
        .. values
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value!.Trim())
            .Distinct(IgnoreCase)
            .Order(IgnoreCase),
    ];

    private static NumberRange? Range(IEnumerable<decimal?> values) =>
        values.OfType<decimal>().ToList() is { Count: > 0 } numbers ? new NumberRange(numbers.Min(), numbers.Max()) : null;
}
