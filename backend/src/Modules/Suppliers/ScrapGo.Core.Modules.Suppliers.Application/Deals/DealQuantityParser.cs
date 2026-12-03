using System.Globalization;
using System.Text.RegularExpressions;

namespace ScrapGo.Core.Modules.Suppliers.Application.Deals;

/// <summary>A parsed amount: the number and, when the text named one, the unit code (NT, LBS, …).</summary>
public sealed record ParsedAmount(decimal Value, string? UnitCode);

/// <summary>
/// Reads the free-text quantity and asking price the current form sends
/// (<c>"20 NT"</c>, <c>"40,000 lbs"</c>, <c>"$195/NT"</c>, <c>"195 per ton"</c>). Pure and
/// strict: anything it can't read for certain is an error, never a guess.
/// </summary>
/// <param name="units">The configured units; their codes, labels and aliases are the words accepted.</param>
public sealed partial class DealQuantityParser(IEnumerable<DealUnit> units)
{
    private readonly Dictionary<string, string> _unitWords = BuildUnitWords(units);

    /// <summary><c>"20 NT"</c>, <c>"20nt"</c>, <c>"40,000 lbs"</c>, <c>"12 pieces"</c>, <c>"10 metric tons"</c>; a bare number has no unit.</summary>
    public bool TryParseQuantity(string? text, out ParsedAmount? amount, out string? error)
    {
        amount = null;
        var match = QuantityPattern().Match(text ?? "");
        if (!match.Success)
        {
            error = "Enter a number and a unit, e.g. 20 NT or 40,000 lbs.";
            return false;
        }

        return TryBuild(match, positive: true, out amount, out error);
    }

    /// <summary><c>"$195/NT"</c>, <c>"195 per ton"</c>, <c>"$0.12/lb"</c>, <c>"$195"</c>.</summary>
    public bool TryParsePrice(string? text, out ParsedAmount? amount, out string? error)
    {
        amount = null;
        var match = PricePattern().Match(text ?? "");
        if (!match.Success)
        {
            error = "Enter a price such as $195/NT or 195 per ton.";
            return false;
        }

        return TryBuild(match, positive: false, out amount, out error);
    }

    /// <summary>A unit word (code, label or alias) as its code; null when unknown.</summary>
    public string? UnitCode(string? word) =>
        word is not null && _unitWords.TryGetValue(Normalize(word), out var code) ? code : null;

    private bool TryBuild(Match match, bool positive, out ParsedAmount? amount, out string? error)
    {
        amount = null;
        var number = match.Groups["number"].Value.Replace(",", "", StringComparison.Ordinal);
        if (!decimal.TryParse(number, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value)
            || (positive && value <= 0))
        {
            error = positive ? "The quantity must be more than 0." : "The price must be a number.";
            return false;
        }

        string? unit = null;
        if (match.Groups["unit"] is { Success: true, Value: var word } && !string.IsNullOrWhiteSpace(word))
        {
            unit = UnitCode(word);
            if (unit is null)
            {
                error = $"'{word.Trim()}' isn't a unit we know. Use {string.Join(", ", _unitWords.Values.Distinct())}.";
                return false;
            }
        }

        amount = new ParsedAmount(value, unit);
        error = null;
        return true;
    }

    private static Dictionary<string, string> BuildUnitWords(IEnumerable<DealUnit> units)
    {
        var words = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var unit in units)
        {
            foreach (var word in unit.Aliases.Append(unit.Code).Append(unit.Label).Append(unit.Quickbase))
            {
                if (!string.IsNullOrWhiteSpace(word))
                {
                    words.TryAdd(Normalize(word), unit.Code);
                }
            }
        }

        return words;
    }

    /// <summary>Lower case, single spaces, no trailing dot ("Lbs." → "lbs").</summary>
    private static string Normalize(string word) =>
        Whitespace().Replace(word.Trim().TrimEnd('.').ToLowerInvariant(), " ");

    // A number with optional thousands separators (1,000 or 1000), optionally decimal; then letters.
    private const string Number = @"(?<number>(?:\d{1,3}(?:,\d{3})+|\d+)(?:\.\d+)?|\.\d+)";

    [GeneratedRegex(@"^\s*" + Number + @"\s*(?<unit>[A-Za-z][A-Za-z .]*?)?\s*$", RegexOptions.CultureInvariant)]
    private static partial Regex QuantityPattern();

    [GeneratedRegex(@"^\s*\$?\s*" + Number + @"\s*(?:(?:/|\bper\b|\ba\b)\s*(?<unit>[A-Za-z][A-Za-z .]*?))?\s*$", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex PricePattern();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
