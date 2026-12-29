// Suppliers come from Quickbase (bqrcgnatz) through the shared query service,
// for holders of suppliers.view_all or suppliers.view_own (B13 scopes the latter).
using ScrapGo.Core.Modules.Suppliers.Application.Suppliers;

namespace ScrapGo.Core.Modules.Suppliers.IntegrationTests.Suppliers;

public class ReadingSuppliers
{
    public class Given_a_supplier_reader(SuppliersSpecFixture fixture) : IClassFixture<SuppliersSpecFixture>
    {
        [Fact]
        public async Task Get_by_record_id_sends_the_detail_query_and_maps_every_field()
        {
            var token = await fixture.SeedSupplierReaderAsync();
            fixture.Quickbase.RespondWith(SupplierResponses.FirstClassAutoSalvage);

            var response = await fixture.SendAsync(HttpMethod.Get, SuppliersSpecFixture.SuppliersPath("/17511"), token);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var query = fixture.Quickbase.Queries.Last();
            Assert.Equal("bqrcgnatz", query.TableId);
            AssertSelectsEveryDetailField(query.Select);
            Assert.Equal("{3.EX.'17511'}", query.Where);

            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            var supplier = body.GetProperty("supplier");
            Assert.Equal(17511, supplier.GetProperty("recordId").GetInt32());
            Assert.Equal("1st Class Auto Salvage", supplier.GetProperty("account").GetString());
            Assert.Equal("2350 Vulcan Rd", supplier.GetProperty("streetAddress").GetString());
            Assert.Equal("Apopka", supplier.GetProperty("city").GetString());
            Assert.Equal("FL", supplier.GetProperty("state").GetString());
            Assert.Equal("United States", supplier.GetProperty("country").GetString());
            Assert.Equal("32703", supplier.GetProperty("zipCode").GetString());
            Assert.Equal("(321) 356-4622", supplier.GetProperty("mainContactPhone").GetString());
            Assert.Equal("David Esteves ", Assert.Single(supplier.GetProperty("mainContactNames").EnumerateArray()).GetString());
            Assert.Equal("Net 5", supplier.GetProperty("paymentTerms").GetString());
            Assert.Equal("pipoe720@hotmail.com", supplier.GetProperty("mainEmail").GetString());
            Assert.Equal("john@scrapgo.com", supplier.GetProperty("leadAssignedTo").GetProperty("email").GetString());
            Assert.Equal(67, supplier.GetProperty("relevantConsumerDistances").GetInt32());
            Assert.Equal(JsonValueKind.Null, supplier.GetProperty("totalActivities").ValueKind);
            Assert.Equal(JsonValueKind.Null, supplier.GetProperty("inStockItemRecords").ValueKind);
            Assert.Equal(257m, supplier.GetProperty("targetConsumerPrice").GetDecimal());
            Assert.Equal(2, supplier.GetProperty("deliveredLast90Days").GetInt32());
            Assert.Equal(2, supplier.GetProperty("deliveredBefore90Days").GetInt32());
            Assert.Equal("Not Exempt", supplier.GetProperty("deadFreight").GetString());
            Assert.Equal("Quickbase", body.GetProperty("freshness").GetProperty("source").GetString());
        }

        // The rest of the Suppliers table comes back grouped, next to the original fields.
        [Fact]
        public async Task Get_by_record_id_maps_the_grouped_fields()
        {
            var token = await fixture.SeedSupplierReaderAsync();
            fixture.Quickbase.RespondWith(SupplierResponses.FirstClassAutoSalvage);

            var response = await fixture.SendAsync(HttpMethod.Get, SuppliersSpecFixture.SuppliersPath("/17511"), token);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var supplier = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("supplier");

            var profile = supplier.GetProperty("profile");
            Assert.Equal("Auto Salvage", profile.GetProperty("companyType").GetString());
            Assert.Equal(28.6934m, profile.GetProperty("latitude").GetDecimal());
            Assert.False(profile.GetProperty("headquarters").GetBoolean());
            Assert.False(profile.GetProperty("isPyp").GetBoolean());
            Assert.Equal(DateTimeOffset.Parse("2024-03-04T15:20:00Z"), profile.GetProperty("dateCreated").GetDateTimeOffset());
            Assert.Equal("dale@scrapgo.com", profile.GetProperty("recordOwner").GetProperty("email").GetString());
            Assert.Equal(JsonValueKind.Null, profile.GetProperty("website").ValueKind);

            var address = supplier.GetProperty("address");
            Assert.Equal("2350 Vulcan Rd", address.GetProperty("street1").GetString());
            Assert.Equal("FL", address.GetProperty("region").GetString());

            var lead = supplier.GetProperty("lead");
            Assert.Equal("Contacted", lead.GetProperty("stage").GetString());
            Assert.Equal("Shipping", lead.GetProperty("stageFormula").GetString());
            Assert.Equal("2026-11-02", lead.GetProperty("followUpDate").GetString());
            Assert.Empty(lead.GetProperty("listOfAssigned").EnumerateArray());

            Assert.Equal("pipoe720@hotmail.com", Assert.Single(supplier.GetProperty("mainContact").GetProperty("emails").EnumerateArray()).GetString());
            Assert.Equal(
                DateTimeOffset.Parse("2026-10-06T18:30:00Z"),
                supplier.GetProperty("activity").GetProperty("dateOfMostRecentCall").GetDateTimeOffset());
            Assert.Equal(3, supplier.GetProperty("deals").GetProperty("numberOfDeals").GetInt32());

            var distances = supplier.GetProperty("distances");
            Assert.Equal(41, distances.GetProperty("consumersWithin500Miles").GetInt32());
            Assert.Equal(18234.56m, distances.GetProperty("totalDistanceMiles").GetDecimal());

            var shipping = supplier.GetProperty("shipping");
            Assert.Equal("2025-01-15", shipping.GetProperty("firstDeliveryDate").GetString());
            Assert.True(shipping.GetProperty("canCreatePurchaseOrder").GetBoolean());
            Assert.Equal(["Shred", "Cast"], shipping.GetProperty("inStockMaterialTypes").EnumerateArray().Select(t => t.GetString()));

            Assert.Equal(10450.25m, supplier.GetProperty("settlement").GetProperty("totalAmount").GetDecimal());
            Assert.Equal(12.5m, supplier.GetProperty("targetPricing").GetProperty("targetOfferMargin").GetDecimal());

            // The sub-endpoints' views are nested too, so the detail carries the whole record.
            Assert.Equal("Connected", supplier.GetProperty("callProspectStatus").GetProperty("lastCallResult").GetString());
            Assert.True(supplier.GetProperty("yardCapabilities").GetProperty("crusherOnSite").GetBoolean());
            Assert.Equal(180m, supplier.GetProperty("targetPricingProgressRail").GetProperty("targetOffer").GetDecimal());
        }

        // Quickbase text that isn't one of the dropdown's values comes back empty.
        [Fact]
        public async Task Unknown_payment_terms_come_back_as_null()
        {
            var token = await fixture.SeedSupplierReaderAsync();
            fixture.Quickbase.RespondWith(SupplierResponses.UnknownPaymentTerms);

            var response = await fixture.SendAsync(HttpMethod.Get, SuppliersSpecFixture.SuppliersPath("/9583"), token);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var supplier = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("supplier");
            Assert.Equal(JsonValueKind.Null, supplier.GetProperty("paymentTerms").ValueKind);
        }

        [Fact]
        public async Task An_unchecked_dead_freight_box_is_exempt()
        {
            var token = await fixture.SeedSupplierReaderAsync();
            fixture.Quickbase.RespondWith(SupplierResponses.DeadFreightUnchecked);

            var response = await fixture.SendAsync(HttpMethod.Get, SuppliersSpecFixture.SuppliersPath("/9583"), token);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var supplier = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("supplier");
            Assert.Equal("Exempt", supplier.GetProperty("deadFreight").GetString());
        }

        [Fact]
        public async Task An_unknown_record_returns_four_hundred_four()
        {
            var token = await fixture.SeedSupplierReaderAsync();
            fixture.Quickbase.RespondWith(SupplierResponses.Empty);

            var response = await fixture.SendAsync(HttpMethod.Get, SuppliersSpecFixture.SuppliersPath("/99999999"), token);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Equal("supplier_not_found", await IdentitySpecFixture.ReadProblemReasonAsync(response));
        }

        [Fact]
        public async Task The_list_sends_the_name_query_sorted_by_name_and_pages()
        {
            var token = await fixture.SeedSupplierReaderAsync();
            fixture.Quickbase.RespondWith(SupplierResponses.NameList);

            var response = await fixture.SendAsync(HttpMethod.Get, SuppliersSpecFixture.SuppliersPath(), token);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var query = fixture.Quickbase.Queries.Last();
            Assert.Equal("bqrcgnatz", query.TableId);
            AssertSelectsEveryDetailField(query.Select);
            Assert.Equal("{8.XEX.''}", query.Where);
            var sort = Assert.Single(query.SortBy!);
            Assert.Equal(8, sort.FieldId);
            Assert.Equal(QuickbaseSortOrder.Ascending, sort.Order);
            Assert.Equal(0, query.Skip);
            Assert.Equal(SupplierService.DefaultTop, query.Top);

            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(35420, body.GetProperty("totalRecords").GetInt32());
            var items = body.GetProperty("items").EnumerateArray().ToList();
            Assert.Equal(4, items.Count);
            Assert.Equal(8701, items[0].GetProperty("recordId").GetInt32());
            Assert.Equal(" C & M Car Crushing Inc", items[0].GetProperty("account").GetString());
            Assert.Equal("\"Cash For Junk Cars\" Michael's Auto & Towing", items[1].GetProperty("account").GetString());
        }

        // Each row carries every detail field, so the frontend picks the columns it shows.
        [Fact]
        public async Task List_items_are_full_supplier_records()
        {
            var token = await fixture.SeedSupplierReaderAsync();
            fixture.Quickbase.RespondWith(SupplierResponses.FirstClassAutoSalvage);

            var response = await fixture.SendAsync(HttpMethod.Get, SuppliersSpecFixture.SuppliersPath(), token);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var item = Assert.Single((await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("items").EnumerateArray());
            Assert.Equal(17511, item.GetProperty("recordId").GetInt32());
            Assert.Equal("1st Class Auto Salvage", item.GetProperty("account").GetString());
            Assert.Equal("Apopka", item.GetProperty("city").GetString());
            Assert.Equal("FL", item.GetProperty("state").GetString());
            Assert.Equal("Net 5", item.GetProperty("paymentTerms").GetString());
            Assert.Equal("john@scrapgo.com", item.GetProperty("leadAssignedTo").GetProperty("email").GetString());
            Assert.Equal(67, item.GetProperty("relevantConsumerDistances").GetInt32());
            Assert.True(item.TryGetProperty("deadFreight", out _));
        }

        [Fact]
        public async Task Search_adds_an_escaped_contains_filter()
        {
            var token = await fixture.SeedSupplierReaderAsync();
            fixture.Quickbase.RespondWith(SupplierResponses.NameList);

            var response = await fixture.SendAsync(
                HttpMethod.Get, SuppliersSpecFixture.SuppliersPath("?search=Michael%27s&skip=50&top=25"), token);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var query = fixture.Quickbase.Queries.Last();
            Assert.Equal("{8.XEX.''}AND{8.CT.'Michael\\'s'}", query.Where);
            Assert.Equal(50, query.Skip);
            Assert.Equal(25, query.Top);
        }

        [Theory]
        [InlineData("?top=0")]
        [InlineData("?top=1001")]
        [InlineData("?skip=-1")]
        public async Task Out_of_range_paging_returns_four_hundred(string queryString)
        {
            var token = await fixture.SeedSupplierReaderAsync();

            var response = await fixture.SendAsync(HttpMethod.Get, SuppliersSpecFixture.SuppliersPath(queryString), token);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("invalid_request", await IdentitySpecFixture.ReadProblemReasonAsync(response));
        }

        [Fact]
        public async Task A_quickbase_failure_returns_five_hundred_two()
        {
            var token = await fixture.SeedSupplierReaderAsync();
            fixture.Quickbase.FailWith(503);

            var response = await fixture.SendAsync(HttpMethod.Get, SuppliersSpecFixture.SuppliersPath("/17511"), token);

            Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
            Assert.Equal("quickbase_unavailable", await IdentitySpecFixture.ReadProblemReasonAsync(response));
        }
    }

    /// <summary>
    /// The detail and list queries: the original fields first, in their order, then the
    /// rest of the table, each field once, and none of the fields left out on purpose.
    /// </summary>
    private static void AssertSelectsEveryDetailField(IReadOnlyList<int>? select)
    {
        Assert.NotNull(select);
        Assert.Equal([3, 8, 9, 10, 11, 64, 12, 355, 123, 320, 301, 74, 28, 133, 116, 346, 129, 214, 321], select.Take(19));
        Assert.Equal(select.Count, select.Distinct().Count());

        // A sample of each group, and the sub-endpoints' fields.
        Assert.Superset(
            new HashSet<int> { 1, 2, 4, 5, 15, 63, 295, 300, 84, 191, 122, 82, 284, 212, 91, 101, 313, 388, 372, 379, 343, 353,
                193, 236, 65, 359, 352, 363 },
            select.ToHashSet());

        // Report links, button/URL formulas (154 embeds an app token), HTML formulas,
        // email templates, files, GetRecords duplicate checks and Today/User formulas.
        Assert.Empty(select.Intersect([6, 89, 90, 154, 130, 149, 150, 270, 233, 153, 119, 268, 305, 312, 319, 405, 92, 103, 142]));
    }

    public class Given_a_caller_without_supplier_access(SuppliersSpecFixture fixture) : IClassFixture<SuppliersSpecFixture>
    {
        // Denied before Quickbase is touched.
        [Fact]
        public async Task A_user_without_a_supplier_view_permission_gets_four_hundred_three_and_no_query_runs()
        {
            var (uid, _) = await fixture.SeedUserAsync();
            var before = fixture.Quickbase.Queries.Count;

            var response = await fixture.SendAsync(HttpMethod.Get, SuppliersSpecFixture.SuppliersPath("/17511"), fixture.CreateToken(uid));

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            Assert.Equal("missing_permission", await IdentitySpecFixture.ReadProblemReasonAsync(response));
            Assert.Equal(before, fixture.Quickbase.Queries.Count);
        }

        [Fact]
        public async Task An_anonymous_caller_gets_four_hundred_one()
        {
            var response = await fixture.Client.GetAsync(SuppliersSpecFixture.SuppliersPath());

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
    }

    public class The_permission_contract
    {
        // Modules can't reference each other, so the string is pinned to Identity's catalog here.
        [Fact]
        public void The_supplier_view_permissions_match_the_catalog()
        {
            Assert.Equal(ScrapGo.Core.Modules.Identity.Domain.Authorization.Permissions.SuppliersViewAll, SupplierPermissions.ViewAll);
            Assert.Equal(ScrapGo.Core.Modules.Identity.Domain.Authorization.Permissions.SuppliersViewOwn, SupplierPermissions.ViewOwn);
            Assert.Equal(ScrapGo.Core.Modules.Identity.Domain.Authorization.Permissions.DealsSubmit, SupplierPermissions.SubmitDeal);
            Assert.Equal(ScrapGo.Core.Modules.Identity.Domain.Authorization.Permissions.SuppliersEditAll, SupplierPermissions.EditAll);
            Assert.Equal(ScrapGo.Core.Modules.Identity.Domain.Authorization.Permissions.SuppliersEditOwn, SupplierPermissions.EditOwn);
        }
    }
}
