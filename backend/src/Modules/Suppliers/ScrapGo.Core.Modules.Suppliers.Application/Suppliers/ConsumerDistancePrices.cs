using System.Globalization;

namespace ScrapGo.Core.Modules.Suppliers.Application.Suppliers;

/// <summary>
/// Builds a Distances row's prices from its four "Query Fetch" multi-text formulas
/// (77 buy prices, 78 units of measure, 71 effective dates, 75 purchase orders).
/// Each runs the same GetRecords on the Consumer Price Sheet, so position i of every
/// list is the same price-sheet record.
/// </summary>
public static class ConsumerDistancePrices
{
    private static readonly string[] DateFormats = ["yyyy-MM-dd", "M-d-yyyy", "M/d/yyyy"];

    /// <param name="onLengthMismatch">Called when the lists differ in length; only the first (shortest length) entries are kept.</param>
    /// <returns>The prices, newest effective date first (undated last).</returns>
    public static IReadOnlyList<ConsumerDistancePriceDto> Parse(
        IReadOnlyList<string> buyPrices,
        IReadOnlyList<string> uoms,
        IReadOnlyList<string> effectiveDates,
        IReadOnlyList<string> purchaseOrders,
        Action? onLengthMismatch = null)
    {
        int[] lengths = [buyPrices.Count, uoms.Count, effectiveDates.Count, purchaseOrders.Count];
        var count = lengths.Min();
        if (lengths.Max() != count)
        {
            onLengthMismatch?.Invoke();
        }

        return
        [
            .. Enumerable.Range(0, count)
                .Select(i => new ConsumerDistancePriceDto(
                    ParsePrice(buyPrices[i]),
                    Blank(uoms[i]),
                    ParseDate(effectiveDates[i]),
                    Blank(purchaseOrders[i])))
                .OrderBy(price => price.EffectiveDate is null)
                .ThenByDescending(price => price.EffectiveDate),
        ];
    }

    /// <summary><c>"$1,250.00"</c> → 1250.00 (rounded to cents); null when empty or not a number.</summary>
    public static decimal? ParsePrice(string? text)
    {
        var cleaned = text?.Replace("$", "", StringComparison.Ordinal).Replace(",", "", StringComparison.Ordinal).Trim();
        return decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.InvariantCulture, out var price)
            ? SupplierPaymentService.Round(price)
            : null;
    }

    /// <summary><c>2026-08-01</c>, <c>08-01-2026</c> or <c>8/1/2026</c>; null when empty or unreadable.</summary>
    public static DateOnly? ParseDate(string? text) =>
        DateOnly.TryParseExact(text?.Trim(), DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;

    private static string? Blank(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
