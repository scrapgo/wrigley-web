// Supplier writes before Quickbase: what the validator accepts and normalizes, and the rows sent. Pure (no host).
using System.Text.Json.Nodes;
using ScrapGo.Core.Modules.Suppliers.Application.Suppliers;
using ScrapGo.Core.Modules.Suppliers.Infrastructure.Quickbase;

namespace ScrapGo.Core.Modules.Suppliers.IntegrationTests.Suppliers;

public class SupplierWriteRowSpecs
{
    private static SaveSupplierRequest Minimal(string? account = "1st Class Auto Salvage") =>
        new(account, null, null, null, null, null, null, null, null);

    private static readonly SupplierYardCapabilitiesInput OnlyScale =
        new(null, null, null, null, null, null, null, null, true, null, null, null, null);

    public class Validating
    {
        [Fact]
        public void Account_is_required()
        {
            var (request, errors) = SupplierWriteValidator.Validate(Minimal("   "));

            Assert.Null(request);
            Assert.Contains("account", errors.Keys);
        }

        [Fact]
        public void Closed_dropdowns_take_the_exact_quickbase_text_without_regard_to_case()
        {
            var (request, errors) = SupplierWriteValidator.Validate(Minimal() with
            {
                State = "or",
                Country = "united states",
                Lead = new(null, null, null, null, "hot", null, null, null, "not a good deal", null, null, null, null, null, null),
                TargetPricingProgressRail = new(180m, "nt", 2m, 20m, 1200m),
            });

            Assert.Empty(errors);
            Assert.Equal("Oregon", request!.State);
            Assert.Equal("United States", request.Country);
            Assert.Equal("Hot", request.Lead!.LatestLeadStatus);
            Assert.Equal("Not a good deal", request.Lead.CallStatus);
            Assert.Equal("NT", request.TargetPricingProgressRail!.TargetUom);
        }

        [Fact]
        public void Bad_values_are_errors_keyed_by_json_path()
        {
            var (request, errors) = SupplierWriteValidator.Validate(Minimal() with
            {
                State = "Ontario",
                Profile = new SupplierProfileInput(
                    null, null, null, null, null, null, null, null, null, null, 91m, null, null, null, null, 0, null, "Maybe", null,
                    null, null, null, "17x", null, null, null, null, null, null, null, null, "not-an-email"),
                Settlement = new("Net 30", new DateOnly(2026, 12, 31), new DateOnly(2026, 12, 1), null, -1m),
                TargetPricingProgressRail = new(-1m, "tons", null, 0m, null),
            });

            Assert.Null(request);
            Assert.Equal(
                [
                    "profile.houseAccount", "profile.latitude", "profile.lkqPlantManagerEmail", "profile.relatedSupplierOffice",
                    "profile.relatedSupplierParent", "settlement.endDate", "settlement.minimumWeightLbs", "settlement.terms", "state",
                    "targetPricingProgressRail.targetFreightPerUom", "targetPricingProgressRail.targetOffer",
                    "targetPricingProgressRail.targetUom",
                ],
                errors.Keys.Order(StringComparer.Ordinal));
        }

        [Fact]
        public void A_user_needs_an_id()
        {
            var (_, errors) = SupplierWriteValidator.Validate(Minimal() with { LeadAssignedTo = new SupplierUserDto(" ", "a@b.c", "A") });

            Assert.Contains("leadAssignedTo.id", errors.Keys);
        }

        [Fact]
        public void Target_pricing_alone_has_unprefixed_keys()
        {
            var (request, errors) = SupplierWriteValidator.Validate(new SupplierTargetPricingProgressRailInput(null, "CWT", -2m, null, null));

            Assert.Null(request);
            Assert.Equal(["trucksPerWeek"], errors.Keys);
        }
    }

    public class Building_rows
    {
        [Fact]
        public void A_create_writes_only_the_values_given()
        {
            var row = SupplierRowBuilder.CreateRow(Minimal() with
            {
                City = "Portland",
                PaymentTerms = PaymentTerms.Net10,
                DeadFreight = DeadFreight.NotExempt,
                LeadAssignedTo = new SupplierUserDto("58121234.abcd", null, null),
                YardCapabilities = OnlyScale,
            });

            Assert.Equal([8, 10, 74, 320, 321, 359], row.Keys.Order());
            Assert.Equal("1st Class Auto Salvage", row[8]!.GetValue<string>());
            Assert.Equal("""{"id":"58121234.abcd"}""", row[74]!.ToJsonString());
            Assert.True(row[321]!.GetValue<bool>());
            Assert.True(row[359]!.GetValue<bool>());
        }

        [Fact]
        public void An_update_replaces_the_top_level_fields_and_each_group_sent_and_clears_nulls()
        {
            var row = SupplierRowBuilder.UpdateRow(17511, Minimal() with
            {
                YardCapabilities = OnlyScale,
                CallProspectStatus = new(LastCallResult.NoAnswerVoiceMail, null, new DateTimeOffset(2026, 12, 30, 15, 0, 0, TimeSpan.FromHours(-8))),
                Settlement = new("Net 5", new DateOnly(2026, 12, 1), null, null, 40000m),
            });

            // Record ID# (merge key), the 9 top-level fields, 13 yard capabilities, 3 call status, 5 settlement.
            Assert.Equal(1 + 9 + 13 + 3 + 5, row.Count);
            Assert.Equal(17511, row[3]!.GetValue<int>());
            Assert.Equal("", row[9]!.GetValue<string>());    // street address cleared
            Assert.Equal("", row[74]!.GetValue<string>());   // lead assigned to cleared
            Assert.False(row[321]!.GetValue<bool>());        // dead freight unchecked (Exempt)
            Assert.False(row[65]!.GetValue<bool>());         // crusher on site unchecked
            Assert.True(row[359]!.GetValue<bool>());
            Assert.Equal("2026-12-30T23:00:00Z", row[181]!.GetValue<string>());
            Assert.Equal("", row[236]!.GetValue<string>());
            Assert.Equal("2026-12-01", row[374]!.GetValue<string>());
            Assert.Equal("", row[379]!.GetValue<string>());  // payment date cleared
            Assert.Equal(40000m, row[377]!.GetValue<decimal>());
            Assert.DoesNotContain(84, row.Keys);             // lead group not sent: untouched
            Assert.DoesNotContain(336, row.Keys);            // target pricing not sent: untouched
        }

        [Fact]
        public void Target_pricing_writes_the_five_stored_fields_and_clears_numbers_with_null()
        {
            var row = SupplierRowBuilder.TargetPricingProgressRailRow(17511, new(180m, "NT", null, 20m, 1200m));

            Assert.Equal([3, 336, 337, 339, 340, 341], row.Keys.Order());
            Assert.Equal(180m, row[336]!.GetValue<decimal>());
            Assert.Equal("NT", row[337]!.GetValue<string>());
            Assert.Null(row[339]);
        }

        [Fact]
        public void Every_row_field_is_writable_and_no_formula_or_lookup_is()
        {
            Assert.DoesNotContain(3, SuppliersTable.Writable);
            foreach (var readOnly in new[] { 342, 346, 345, 347, 348, 349, 352, 358, 363, 75, 97, 136, 192, 197, 238 })
            {
                Assert.DoesNotContain(readOnly, SuppliersTable.Writable);
            }
        }

        [Fact]
        public void The_duplicate_check_finds_this_create_by_account_street_and_creation_time()
        {
            var startedAt = new DateTimeOffset(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);

            var where = QuickbaseSupplierWriter.DuplicateCheck(Minimal("O'Neil Metals") with { StreetAddress = "1 Main St" }, startedAt);

            Assert.Equal(
                $"{{8.EX.'O\\'Neil Metals'}}AND{{1.OAF.'{startedAt.AddMinutes(-1).ToUnixTimeMilliseconds()}'}}AND{{9.EX.'1 Main St'}}",
                where);
        }
    }
}
