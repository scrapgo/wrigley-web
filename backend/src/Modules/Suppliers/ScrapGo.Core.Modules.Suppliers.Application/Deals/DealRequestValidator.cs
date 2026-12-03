using System.Globalization;

namespace ScrapGo.Core.Modules.Suppliers.Application.Deals;

/// <summary>A deal that passed validation, with its choices resolved.</summary>
public sealed record ValidatedDeal(
    DealChoice Material,
    string? MaterialOther,
    decimal Quantity,
    DealUnit Unit,
    DealChoice Packaging,
    DateOnly ReadyToShipBy,
    decimal? AskingPrice,
    DealUnit? AskingPriceUnit,
    string? QuantityText,
    string? AskingPriceText,
    string? Notes);

/// <summary>
/// Checks a <see cref="SubmitDealRequest"/> against the configured choices. Pure:
/// errors are keyed by the request's (camelCase) property names, so the form can show
/// each one under its input.
/// </summary>
public static class DealRequestValidator
{
    public const int MaxNotesLength = 4000;

    public const int MaxOtherTextLength = 200;

    public static (ValidatedDeal? Deal, IReadOnlyDictionary<string, string[]> Errors) Validate(
        SubmitDealRequest request, DealOptions options, DealQuantityParser parser, DateOnly today)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        void Error(string field, string message) =>
            (errors.TryGetValue(field, out var list) ? list : errors[field] = []).Add(message);

        // Material type.
        var material = Find(options.MaterialTypes, request.MaterialType);
        var other = Clean(request.MaterialTypeOther);
        if (material is null)
        {
            Error("materialType", string.IsNullOrWhiteSpace(request.MaterialType) ? "Choose a material type." : "That material type isn't one we know.");
        }
        else if (material.Quickbase is null)
        {
            Error("materialType", $"{material.Label} can't be submitted online yet. Choose Other and describe it.");
        }
        else if (material.RequiresOtherText && other is null)
        {
            Error("materialTypeOther", "Describe the material.");
        }

        if (other is { Length: > MaxOtherTextLength })
        {
            Error("materialTypeOther", $"Keep it to {MaxOtherTextLength} characters.");
        }

        // Quantity: the numbers win; the text fills in what they leave out.
        var quantity = request.Quantity;
        var unit = FindUnit(options, request.Unit);
        if (!string.IsNullOrWhiteSpace(request.Unit) && unit is null)
        {
            Error("unit", "That unit isn't one we know.");
        }

        if (quantity is null || unit is null)
        {
            if (string.IsNullOrWhiteSpace(request.QuantityText))
            {
                if (quantity is null)
                {
                    Error("quantity", "Enter the estimated quantity.");
                }

                if (unit is null && string.IsNullOrWhiteSpace(request.Unit))
                {
                    Error("unit", "Choose a unit.");
                }
            }
            else if (!parser.TryParseQuantity(request.QuantityText, out var parsed, out var parseError))
            {
                Error("quantityText", parseError!);
            }
            else
            {
                quantity ??= parsed!.Value;
                unit ??= FindUnit(options, parsed!.UnitCode);
                if (unit is null && string.IsNullOrWhiteSpace(request.Unit))
                {
                    Error("quantityText", "Add a unit, e.g. 20 NT or 40,000 lbs.");
                }
            }
        }

        if (quantity is <= 0)
        {
            Error("quantity", "The quantity must be more than 0.");
        }

        // Packaging.
        var packaging = Find(options.Packagings, request.Packaging);
        if (packaging is null)
        {
            Error("packaging", string.IsNullOrWhiteSpace(request.Packaging) ? "Choose the packaging." : "That packaging isn't one we know.");
        }
        else if (packaging.Quickbase is null)
        {
            Error("packaging", $"{packaging.Label} can't be submitted online yet. Choose another packaging.");
        }

        // Ready to ship by.
        DateOnly readyBy = default;
        if (string.IsNullOrWhiteSpace(request.ReadyToShipBy))
        {
            Error("readyToShipBy", "Choose the date it's ready to ship.");
        }
        else if (!DateOnly.TryParseExact(request.ReadyToShipBy.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out readyBy))
        {
            Error("readyToShipBy", "Use a date like 2026-12-15.");
        }
        else if (readyBy < today)
        {
            Error("readyToShipBy", "The date must be today or later.");
        }

        // Asking price: optional; the numbers win over the text.
        var price = request.AskingPrice;
        var priceUnit = FindUnit(options, request.AskingPriceUnit);
        if (!string.IsNullOrWhiteSpace(request.AskingPriceUnit) && priceUnit is null)
        {
            Error("askingPriceUnit", "That unit isn't one we know.");
        }

        if (price is null && !string.IsNullOrWhiteSpace(request.AskingPriceText))
        {
            if (parser.TryParsePrice(request.AskingPriceText, out var parsed, out var parseError))
            {
                price = parsed!.Value;
                priceUnit ??= FindUnit(options, parsed.UnitCode);
            }
            else
            {
                Error("askingPriceText", parseError!);
            }
        }

        if (price is < 0)
        {
            Error("askingPrice", "The price can't be negative.");
        }

        // Notes.
        var notes = Clean(request.Notes);
        if (notes is { Length: > MaxNotesLength })
        {
            Error("notes", $"Keep the notes to {MaxNotesLength:N0} characters.");
        }

        if (errors.Count > 0)
        {
            return (null, errors.ToDictionary(e => e.Key, e => e.Value.ToArray(), StringComparer.Ordinal));
        }

        return (new ValidatedDeal(
            material!,
            material!.RequiresOtherText ? other : null,
            quantity!.Value,
            unit!,
            packaging!,
            readyBy,
            price,
            price is null ? null : priceUnit,
            Clean(request.QuantityText),
            Clean(request.AskingPriceText),
            notes), new Dictionary<string, string[]>());
    }

    private static DealChoice? Find(IEnumerable<DealChoice> choices, string? code) =>
        string.IsNullOrWhiteSpace(code) ? null : choices.FirstOrDefault(c => string.Equals(c.Code, code.Trim(), StringComparison.OrdinalIgnoreCase));

    private static DealUnit? FindUnit(DealOptions options, string? code) =>
        string.IsNullOrWhiteSpace(code) ? null : options.Units.FirstOrDefault(u => string.Equals(u.Code, code.Trim(), StringComparison.OrdinalIgnoreCase));

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
