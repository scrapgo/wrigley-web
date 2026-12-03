namespace ScrapGo.Core.Modules.Suppliers.IntegrationTests.Deals;

public sealed class DealListSpecs
{
    public sealed class Given_an_internal_deal_reader(SuppliersSpecFixture fixture) : IClassFixture<SuppliersSpecFixture>
    {
        [Fact]
        public async Task Lists_deals_from_quickbase()
        {
            var token = await fixture.SeedScrapGoUserAsync();
            fixture.Quickbase.RespondWith(
                """{"data":[],"fields":[],"metadata":{"totalRecords":0}}""");

            var response = await fixture.SendAsync(HttpMethod.Get, "/api/suppliers/deals?skip=10&top=25", token);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(10, body.GetProperty("skip").GetInt32());
            Assert.Equal(25, body.GetProperty("top").GetInt32());
            Assert.Empty(body.GetProperty("items").EnumerateArray());
            Assert.Equal("br8c2fswd", Assert.Single(fixture.Quickbase.Queries).TableId);
        }

        [Fact]
        public async Task Reports_quickbase_failure_as_bad_gateway()
        {
            var token = await fixture.SeedScrapGoUserAsync();
            fixture.Quickbase.FailWith(503);

            var response = await fixture.SendAsync(HttpMethod.Get, "/api/suppliers/deals", token);

            Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
            Assert.Equal("quickbase_unavailable", await IdentitySpecFixture.ReadProblemReasonAsync(response));
        }

        [Fact]
        public async Task Maps_sort_fields_case_insensitively()
        {
            var token = await fixture.SeedScrapGoUserAsync();
            var before = fixture.Quickbase.Queries.Count;
            fixture.Quickbase.RespondWith("""{"data":[],"fields":[],"metadata":{"totalRecords":0}}""");

            var response = await fixture.SendAsync(HttpMethod.Get, "/api/suppliers/deals?sortBy=dealid&sortDir=DESC", token);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var sort = Assert.Single(Assert.Single(fixture.Quickbase.Queries.Skip(before)).SortBy!);
            Assert.Equal(62, sort.FieldId);
            Assert.Equal(QuickbaseSortOrder.Descending, sort.Order);
        }

        [Theory]
        [InlineData("?dateFrom=not-a-date")]
        [InlineData("?dateFrom=2026-02-01&dateTo=2026-01-01")]
        [InlineData("?skip=-1")]
        [InlineData("?top=0")]
        [InlineData("?top=1001")]
        [InlineData("?sortDir=sideways")]
        public async Task Rejects_invalid_query_parameters_without_calling_quickbase(string query)
        {
            var token = await fixture.SeedScrapGoUserAsync();
            var before = fixture.Quickbase.Queries.Count;

            var response = await fixture.SendAsync(HttpMethod.Get, $"/api/suppliers/deals{query}", token);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("invalid_query", await IdentitySpecFixture.ReadProblemReasonAsync(response));
            Assert.Equal(before, fixture.Quickbase.Queries.Count);
        }
    }

    public sealed class Given_an_external_user(SuppliersSpecFixture fixture) : IClassFixture<SuppliersSpecFixture>
    {
        [Fact]
        public async Task Lists_linked_supplier_deals_without_internal_fields()
        {
            var token = await fixture.SeedExternalSupplierUserAsync(17511);
            var before = fixture.Quickbase.Queries.Count;
            fixture.Quickbase.RespondWith(
                """{"data":[{"3":{"value":9001},"62":{"value":"DEAL-1"},"22":{"value":["Ferrous"]},"25":{"value":20},"23":{"value":"NT"},"24":{"value":["Baled"]},"9":{"value":"Ready"},"31":{"value":195.0},"17":{"value":"Internal notes"},"30":{"value":"Deal Uploaded"},"59":{"value":"Good Deal"},"1":{"value":"2026-12-01T00:00:00Z"}}],"fields":[],"metadata":{"totalRecords":1}}""");

            var response = await fixture.SendAsync(HttpMethod.Get, "/api/suppliers/17511/deals", token);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            var deal = Assert.Single(body.GetProperty("items").EnumerateArray());
            Assert.Equal("DEAL-1", deal.GetProperty("dealId").GetString());
            Assert.Equal(195m, deal.GetProperty("targetPrice").GetDecimal());
            Assert.False(deal.TryGetProperty("summary", out _));
            Assert.False(deal.TryGetProperty("agentStatus", out _));
            var query = Assert.Single(fixture.Quickbase.Queries.Skip(before));
            Assert.Equal("{34.EX.'17511'}", query.Where);
        }

        [Fact]
        public async Task Cannot_list_deals_for_a_supplier_outside_their_scope()
        {
            var token = await fixture.SeedExternalSupplierUserAsync(17511);
            var before = fixture.Quickbase.Queries.Count;

            var response = await fixture.SendAsync(HttpMethod.Get, "/api/suppliers/9583/deals", token);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Equal(before, fixture.Quickbase.Queries.Count);
        }

        [Fact]
        public async Task Cannot_list_internal_deal_pipeline()
        {
            var token = await fixture.SeedExternalSupplierUserAsync(17511);
            var before = fixture.Quickbase.Queries.Count;

            var response = await fixture.SendAsync(HttpMethod.Get, "/api/suppliers/deals", token);

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            Assert.Equal(before, fixture.Quickbase.Queries.Count);
        }
    }
}
