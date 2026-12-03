// What a validated deal becomes in Quickbase: the Deal Opportunity row and its Deal Inventory line.
using System.Text.Json.Nodes;
using ScrapGo.Core.Modules.Suppliers.Application.Deals;

namespace ScrapGo.Core.Modules.Suppliers.IntegrationTests.Deals;

public class DealRecordBuilderSpecs
{
    private static readonly DateOnly Today = new(2026, 12, 2);

    private static readonly DealSubmission Submission =
        new(17511, "uid-123", "3f2b8c1e-key", new DateTimeOffset(2026, 12, 2, 15, 4, 5, TimeSpan.Zero));

    private static SubmitDealRequest Request(
        string material = "CRUSHED_CARS_NO_MOTORS",
        string? other = null,
        decimal? quantity = 20,
        string? unit = "NT",
        string? quantityText = "20 NT",
        string packaging = "CRUSHED_FLATTENED",
        string? ready = "2026-12-15",
        decimal? price = 195.00m,
        string? priceUnit = "NT",
        string? priceText = null,
        string? notes = "Gate code 4411, forklift on site") =>
        new(material, other, quantity, unit, quantityText, packaging, ready, price, priceUnit, priceText, notes);

    private static (ValidatedDeal? Deal, IReadOnlyDictionary<string, string[]> Errors) Validate(SubmitDealRequest request) =>
        DealRequestValidator.Validate(request, DealSpecOptions.Configured, DealSpecOptions.Parser, Today);

    private static ValidatedDeal Valid(SubmitDealRequest request)
    {
        var (deal, errors) = Validate(request);
        Assert.True(deal is not null, string.Join("; ", errors.Select(e => $"{e.Key}: {string.Join(", ", e.Value)}")));
        return deal!;
    }

    private static IReadOnlyDictionary<int, JsonNode?> Row(SubmitDealRequest request) =>
        DealRecordBuilder.DealRow(Valid(request), Submission, "Deal Uploaded");

    public class The_deal_row
    {
        [Fact]
        public void Matches_the_example_payload()
        {
            var row = Row(Request());

            Assert.Equal(17511, row[34]!.GetValue<int>());
            Assert.Equal("""["Crushed Cars WITHOUT Motors"]""", row[22]!.ToJsonString());
            Assert.Equal(20m, row[25]!.GetValue<decimal>());
            Assert.Equal("NT", row[23]!.GetValue<string>());
            Assert.Equal("""["Crushed / Flattened"]""", row[24]!.ToJsonString());
            Assert.Equal("Ready to ship by 12/15/2026", row[9]!.GetValue<string>());
            Assert.Equal(195.00m, row[31]!.GetValue<decimal>());
            Assert.Equal(
                "Portal: Crushed Cars w/o Motors · 20 NT · Crushed / Flattened · ready 12/15/2026 · ask $195.00/NT",
                row[17]!.GetValue<string>());
            Assert.Equal("Deal Uploaded", row[30]!.GetValue<string>());
            Assert.Equal([9, 16, 17, 22, 23, 24, 25, 30, 31, 34], row.Keys.Order());
        }

        [Fact]
        public void The_description_has_the_notes_then_the_portal_block()
        {
            var description = Row(Request(priceText: "$195/NT", price: null, priceUnit: null))[16]!.GetValue<string>();

            Assert.Equal(
                """
                Gate code 4411, forklift on site

                --- Submitted via Supplier Portal ---
                Quantity entered: 20 NT
                Asking price entered: $195/NT
                Asking price unit: NT
                Submitted at: 2026-12-02 15:04:05 UTC
                Submitted by: uid-123
                Idempotency key: 3f2b8c1e-key
                """.ReplaceLineEndings("\n"),
                description);
        }

        [Fact]
        public void Never_writes_lookups_formulas_or_built_ins()
        {
            var row = DealRecordBuilder.DealRow(Valid(Request()), Submission, "Deal Uploaded", assignTo: "56760321.ab12");

            Assert.DoesNotContain(51, row.Keys);
            Assert.DoesNotContain(row.Keys, fieldId => fieldId is >= 1 and <= 5);
            Assert.All(row.Keys, fieldId => Assert.Contains(fieldId, DealOpportunityFields.Writable));
            Assert.Equal("""{"id":"56760321.ab12"}""", row[7]!.ToJsonString());
            Assert.Equal("2026-12-02T15:04:05Z", row[13]!.GetValue<string>());
        }

        [Fact]
        public void Without_an_asking_price_target_price_is_left_out()
        {
            var row = Row(Request(price: null, priceUnit: null));

            Assert.DoesNotContain(31, row.Keys);
            Assert.EndsWith("ready 12/15/2026", row[17]!.GetValue<string>());
            Assert.Contains("Asking price entered: none", row[16]!.GetValue<string>());
        }

        [Fact]
        public void Other_puts_the_suppliers_material_first_in_the_description()
        {
            var row = Row(Request(material: "OTHER", other: "Mixed rotors"));

            Assert.Equal("""["_other"]""", row[22]!.ToJsonString());
            Assert.StartsWith("Material (Other): Mixed rotors\n\nGate code 4411", row[16]!.GetValue<string>());
            Assert.StartsWith("Portal: Other: Mixed rotors · ", row[17]!.GetValue<string>());
        }

        [Theory]
        [InlineData("CRUSHED_CARS_NO_MOTORS", "Crushed Cars WITHOUT Motors")]
        [InlineData("CRUSHED_CARS_WITH_MOTORS", "Crushed Cars WITH Motors")]
        [InlineData("AL_RADIATORS", "Radiators")]
        [InlineData("AUTO_BATTERIES", "Batteries")]
        [InlineData("HARNESS_WIRE", "CAR HARNESS WIRE")]
        [InlineData("AL_MOTORS", "Aluminum motors")]
        public void Each_material_code_maps_to_its_exact_quickbase_choice(string code, string quickbase) =>
            Assert.Equal(new JsonArray(quickbase).ToJsonString(), Row(Request(material: code))[22]!.ToJsonString());

        [Theory]
        [InlineData("CRUSHED_FLATTENED", "Crushed / Flattened")]
        [InlineData("LOOSE", "Loose")]
        [InlineData("BALED", "Bales")]
        [InlineData("WRAPPED_PALLETIZED", "Wrapped / Palletized")]
        [InlineData("BOXED", "Boxed")]
        public void Each_packaging_code_maps_to_its_exact_preparation_choice(string code, string quickbase) =>
            Assert.Equal(new JsonArray(quickbase).ToJsonString(), Row(Request(packaging: code))[24]!.ToJsonString());

        [Theory]
        [InlineData("NT", "NT")]
        [InlineData("GT", "GT")]
        [InlineData("MT", "MT")]
        [InlineData("LBS", "LBS")]
        [InlineData("PIECES", "Pieces")]
        public void Each_unit_maps_to_its_measurement_choice(string code, string quickbase) =>
            Assert.Equal(quickbase, Row(Request(unit: code, quantityText: null))[23]!.GetValue<string>());
    }

    public class The_inventory_line
    {
        [Fact]
        public void Links_the_deal_with_the_quantity_and_unit_only()
        {
            var row = DealRecordBuilder.InventoryRow(Valid(Request(quantity: 40000, unit: "LBS", quantityText: null)), dealRecordId: 1234);

            Assert.Equal([7, 8, 11], row.Keys.Order());
            Assert.Equal(1234, row[11]!.GetValue<int>());
            Assert.Equal(40000m, row[7]!.GetValue<decimal>());
            Assert.Equal("LBS", row[8]!.GetValue<string>());
        }

        [Fact]
        public void Pieces_are_written_as_pieces() =>
            Assert.Equal("Pieces", DealRecordBuilder.InventoryRow(Valid(Request(unit: "PIECES", quantityText: null)), 1)[8]!.GetValue<string>());
    }

    public class Validation
    {
        [Fact]
        public void Text_alone_is_parsed_while_the_form_has_one_quantity_box()
        {
            var deal = Valid(Request(quantity: null, unit: null, quantityText: "40,000 lbs", price: null, priceUnit: null, priceText: "$0.12/lb"));

            Assert.Equal(40000m, deal.Quantity);
            Assert.Equal("LBS", deal.Unit.Code);
            Assert.Equal(0.12m, deal.AskingPrice);
            Assert.Equal("LBS", deal.AskingPriceUnit!.Code);
        }

        [Fact]
        public void The_numbers_win_over_the_text()
        {
            var deal = Valid(Request(quantity: 18, unit: "GT", quantityText: "20 NT"));

            Assert.Equal((18m, "GT"), (deal.Quantity, deal.Unit.Code));
            Assert.Equal("20 NT", deal.QuantityText);
        }

        [Theory]
        [InlineData("materialType", "")]
        [InlineData("materialType", "GOLD")]
        [InlineData("materialType", "CAST_IRON_MOTORS")]
        [InlineData("materialTypeOther", "OTHER")]
        public void A_material_problem_is_keyed_to_its_field(string field, string material) =>
            Assert.Contains(field, Validate(Request(material: material)).Errors.Keys);

        [Fact]
        public void An_unreadable_quantity_is_an_error_not_a_guess() =>
            Assert.Equal(["quantityText"], Validate(Request(quantity: null, unit: null, quantityText: "a truckload")).Errors.Keys);

        [Fact]
        public void A_quantity_text_without_a_unit_needs_one() =>
            Assert.Equal(["quantityText"], Validate(Request(quantity: null, unit: null, quantityText: "20")).Errors.Keys);

        [Fact]
        public void A_bare_number_takes_the_unit_field() =>
            Assert.Equal("MT", Valid(Request(quantity: null, unit: "MT", quantityText: "20")).Unit.Code);

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void The_quantity_must_be_more_than_zero(int quantity) =>
            Assert.Contains("quantity", Validate(Request(quantity: quantity)).Errors.Keys);

        [Theory]
        [InlineData("2026-12-01")]
        [InlineData("12/15/2026")]
        [InlineData("soon")]
        [InlineData(null)]
        public void Ready_to_ship_by_is_a_date_today_or_later(string? ready) =>
            Assert.Equal(["readyToShipBy"], Validate(Request(ready: ready)).Errors.Keys);

        [Fact]
        public void Today_is_allowed() => Assert.Equal(Today, Valid(Request(ready: "2026-12-02")).ReadyToShipBy);

        [Fact]
        public void A_negative_price_is_refused() =>
            Assert.Equal(["askingPrice"], Validate(Request(price: -1)).Errors.Keys);

        [Fact]
        public void Notes_are_capped_at_four_thousand_characters()
        {
            Assert.Equal(["notes"], Validate(Request(notes: new string('x', 4001))).Errors.Keys);
            Assert.NotNull(Valid(Request(notes: new string('x', 4000))));
        }

        [Fact]
        public void Every_error_is_reported_at_once() =>
            Assert.Equal(
                ["materialType", "packaging", "quantity", "readyToShipBy", "unit"],
                Validate(new SubmitDealRequest(null, null, null, null, null, null, null, null, null, null, null)).Errors.Keys.Order());
    }

    public class The_configured_maps
    {
        [Fact]
        public void Pass_the_startup_check() =>
            Assert.True(new DealOptionsValidator().Validate(null, DealSpecOptions.Configured).Succeeded);

        [Fact]
        public void Cast_iron_motors_is_unmapped_until_its_choice_is_decided() =>
            Assert.Null(DealSpecOptions.Configured.MaterialTypes.Single(m => m.Code == "CAST_IRON_MOTORS").Quickbase);

        [Fact]
        public void A_duplicate_code_fails_the_startup_check()
        {
            var options = new DealOptions
            {
                MaterialTypes = [new() { Code = "A", Label = "A" }, new() { Code = "a", Label = "A again" }],
                Packagings = [new() { Code = "P", Label = "P", Quickbase = "P" }],
                Units = [new() { Code = "NT", Label = "NT", Quickbase = "NT" }],
            };

            Assert.False(new DealOptionsValidator().Validate(null, options).Succeeded);
        }
    }
}
