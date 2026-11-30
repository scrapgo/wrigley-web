namespace ScrapGo.Core.Modules.Suppliers.Infrastructure.Quickbase;

/// <summary>
/// The Quickbase Distances table (<c>brxnbvefa</c>): one row per supplier–consumer
/// pair (field 6 "Unique" = "{supplierId}-{consumerId}"), linked to the supplier by field 8.
/// </summary>
public static class DistancesTable
{
    public const string TableId = "brxnbvefa";

    public const int RecordId = 3;

    /// <summary>The supplier's Record ID# (Suppliers table field 3).</summary>
    public const int RelatedSupplier = 8;

    /// <summary>Field 9, "Supplier - Account".</summary>
    public const int SupplierAccount = 9;

    /// <summary>The consumer's Record ID#.</summary>
    public const int RelatedConsumer = 10;

    /// <summary>Field 11, "Consumer - Account".</summary>
    public const int ConsumerAccount = 11;

    /// <summary>Field 42, "Consumer - City".</summary>
    public const int ConsumerCity = 42;

    /// <summary>Field 32, "Consumer - State" (2 letters).</summary>
    public const int ConsumerState = 32;

    /// <summary>Field 66, "Haversine Miles": straight-line miles, filled by a nightly script (0 until then).</summary>
    public const int HaversineMiles = 66;

    /// <summary>Field 30, "Distance in Miles": road miles ([Distance meters]/1000/1.609).</summary>
    public const int DistanceMiles = 30;

    /// <summary>Field 74, the supplier's target material (lookup; the same on every row of a supplier).</summary>
    public const int Material = 74;

    /// <summary>Field 68, the target material's record id that 71/75/77/78 match on; 0 when the supplier has none.</summary>
    public const int RelatedMaterial = 68;

    /// <summary>Field 77, "Query Fetch Buy Prices" (multi-text GetRecords on the Consumer Price Sheet, field 92).</summary>
    public const int BuyPrices = 77;

    /// <summary>Field 78, "Query Fetch Buy Unit of Measure" (price sheet field 12), parallel to 77.</summary>
    public const int BuyUoms = 78;

    /// <summary>Field 71, "Query Fetch Effective Dates" (price sheet field 10), parallel to 77.</summary>
    public const int EffectiveDates = 71;

    /// <summary>Field 75, "Query Fetch Purchase Orders" (price sheet field 55), parallel to 77.</summary>
    public const int PurchaseOrders = 75;

    /// <summary>
    /// The radius query's fields. 71, 75, 77 and 78 are GetRecords formulas: never put
    /// them in a where clause, filter them in the API.
    /// </summary>
    public static readonly IReadOnlyList<int> Fields =
    [
        RecordId, RelatedSupplier, SupplierAccount, RelatedConsumer, ConsumerAccount, ConsumerCity, ConsumerState,
        HaversineMiles, DistanceMiles, Material, RelatedMaterial, BuyPrices, BuyUoms, EffectiveDates, PurchaseOrders,
    ];

    /// <summary>Field 66 for <see cref="RadiusBasis.Haversine"/>, 30 for <see cref="RadiusBasis.Route"/>.</summary>
    public static int DistanceField(RadiusBasis basis) => basis == RadiusBasis.Route ? DistanceMiles : HaversineMiles;

    /// <summary>
    /// <c>{8.EX.'17511'}AND{66.GT.0}AND{66.LTE.500}</c>: the supplier's consumers within
    /// the radius whose distance is calculated. Both values are integers, so nothing needs escaping.
    /// </summary>
    public static string WithinRadius(int supplierRecordId, int radiusMiles, RadiusBasis basis)
    {
        var field = DistanceField(basis);
        return $"{{{RelatedSupplier}.EX.'{supplierRecordId}'}}AND{{{field}.GT.0}}AND{{{field}.LTE.{radiusMiles}}}";
    }

    /// <summary>
    /// A multi-text value as a list: normally a JSON array of strings, but a single string
    /// is split on <c>;</c> or newlines. Items are trimmed and blanks dropped; <c>[]</c>,
    /// <c>""</c> and null are empty.
    /// </summary>
    public static IReadOnlyList<string> MultiText(JsonElement? value) => value is { } element
        ? element.ValueKind switch
        {
            JsonValueKind.Array => [.. element.EnumerateArray().Select(ItemText).Where(text => text is not null).Select(text => text!)],
            JsonValueKind.String => [.. Split(element.GetString())],
            JsonValueKind.Number => [element.GetRawText()],
            _ => [],
        }
        : [];

    private static string? ItemText(JsonElement item) => item.ValueKind switch
    {
        JsonValueKind.String when !string.IsNullOrWhiteSpace(item.GetString()) => item.GetString()!.Trim(),
        JsonValueKind.Number => item.GetRawText(),
        _ => null,
    };

    private static IEnumerable<string> Split(string? text) =>
        (text ?? "").Split([';', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
