// The free-text quantity and asking price the current Submit a Deal form sends.
using ScrapGo.Core.Modules.Suppliers.Application.Deals;

namespace ScrapGo.Core.Modules.Suppliers.IntegrationTests.Deals;

public class DealQuantityParserSpecs
{
    private static readonly DealQuantityParser Parser = DealSpecOptions.Parser;

    [Theory]
    [InlineData("20 NT", "20", "NT")]
    [InlineData("20nt", "20", "NT")]
    [InlineData(" 20  Nt ", "20", "NT")]
    [InlineData("40,000 lbs", "40000", "LBS")]
    [InlineData("40000 pounds", "40000", "LBS")]
    [InlineData("1 lb", "1", "LBS")]
    [InlineData("15 pcs", "15", "PIECES")]
    [InlineData("12 pieces", "12", "PIECES")]
    [InlineData("18 GT", "18", "GT")]
    [InlineData("10 metric tons", "10", "MT")]
    [InlineData("2.5 tons", "2.5", "NT")]
    [InlineData("22 net tons", "22", "NT")]
    [InlineData("3 gross tons", "3", "GT")]
    [InlineData("1,250,000 lbs.", "1250000", "LBS")]
    [InlineData("20", "20", null)]
    public void Reads_a_quantity(string text, string value, string? unit)
    {
        Assert.True(Parser.TryParseQuantity(text, out var amount, out var error), error);
        Assert.Equal(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture), amount!.Value);
        Assert.Equal(unit, amount.UnitCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("twenty NT")]
    [InlineData("20 bananas")]
    [InlineData("-5 NT")]
    [InlineData("0 NT")]
    [InlineData("20 NT 30 GT")]
    [InlineData("1,2,3 NT")]
    [InlineData("NT 20")]
    [InlineData("20-30 NT")]
    public void Refuses_what_it_cannot_read_for_certain(string text)
    {
        Assert.False(Parser.TryParseQuantity(text, out var amount, out var error));
        Assert.Null(amount);
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Theory]
    [InlineData("$195/NT", "195", "NT")]
    [InlineData("195 per ton", "195", "NT")]
    [InlineData("$0.12/lb", "0.12", "LBS")]
    [InlineData("$ 1,250.50 / gt", "1250.50", "GT")]
    [InlineData("$195", "195", null)]
    [InlineData("195", "195", null)]
    [InlineData("0", "0", null)]
    [InlineData("$40 per piece", "40", "PIECES")]
    public void Reads_a_price(string text, string value, string? unit)
    {
        Assert.True(Parser.TryParsePrice(text, out var amount, out var error), error);
        Assert.Equal(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture), amount!.Value);
        Assert.Equal(unit, amount.UnitCode);
    }

    [Theory]
    [InlineData("about $195")]
    [InlineData("$195/banana")]
    [InlineData("-$5/NT")]
    [InlineData("best offer")]
    public void Refuses_a_price_it_cannot_read(string text) =>
        Assert.False(Parser.TryParsePrice(text, out _, out _));
}
