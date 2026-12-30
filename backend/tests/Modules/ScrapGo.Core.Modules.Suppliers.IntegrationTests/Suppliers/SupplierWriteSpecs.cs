// POST /api/suppliers, PUT /api/suppliers/{recordId}, PUT /api/suppliers/{recordId}/target-pricing-progress-rail.
using System.Net.Http.Headers;

namespace ScrapGo.Core.Modules.Suppliers.IntegrationTests.Suppliers;

public class SupplierWriteSpecs
{
    private const string SuppliersTable = "bqrcgnatz";

    private static object Supplier() => new
    {
        account = "1st Class Auto Salvage",
        streetAddress = "123 Industrial Way",
        city = "Portland",
        state = "OR",
        country = "United States",
        paymentTerms = "Net 10",
        deadFreight = "Not Exempt",
        yardCapabilities = new { hasScale = true },
        targetPricingProgressRail = new { targetOffer = 180, targetUom = "NT", trucksPerWeek = 2, targetFreightPerUom = 20, targetFreightCost = 1200 },
        targetBreakEven = 999, // read-only: ignored
    };

    private static async Task<HttpResponseMessage> SendAsync(
        SuppliersSpecFixture fixture, HttpMethod method, string path, string token, object body, string? idempotencyKey = null)
    {
        var request = new HttpRequestMessage(method, path)
        {
            Headers = { Authorization = new AuthenticationHeaderValue("Bearer", token) },
            Content = JsonContent.Create(body),
        };
        if (idempotencyKey is not null)
        {
            request.Headers.Add("Idempotency-Key", idempotencyKey);
        }

        return await fixture.Client.SendAsync(request);
    }

    private static void Reset(SuppliersSpecFixture fixture)
    {
        fixture.Writer.Reset();
        fixture.Idempotency.Entries.Clear();
        fixture.Quickbase.Queries.Clear();
        fixture.Quickbase.ForcedRefreshes.Clear();
        fixture.Quickbase.RespondWith(SupplierResponses.FirstClassAutoSalvage);
    }

    public class Given_an_internal_supplier_editor(SuppliersSpecFixture fixture) : IClassFixture<SuppliersSpecFixture>
    {
        [Fact]
        public async Task Create_inserts_the_supplier_and_returns_it_re_read_from_quickbase()
        {
            Reset(fixture);
            var token = await fixture.SeedSupplierEditorAsync();

            var response = await SendAsync(fixture, HttpMethod.Post, "/api/suppliers", token, Supplier());

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var insert = Assert.Single(fixture.Writer.InsertsInto(SuppliersTable));
            var row = insert.Rows[0];
            Assert.Equal("Oregon", row[11]!.GetValue<string>());
            Assert.Equal("Net 10", row[320]!.GetValue<string>());
            Assert.True(row[321]!.GetValue<bool>());
            Assert.True(row[359]!.GetValue<bool>());
            Assert.Equal(180m, row[336]!.GetValue<decimal>());
            Assert.DoesNotContain(342, row.Keys);
            Assert.DoesNotContain(65, row.Keys); // not sent on a create: Quickbase default
            Assert.StartsWith("{8.EX.'1st Class Auto Salvage'}AND{1.OAF.'", insert.DuplicateCheck);

            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            var recordId = body.GetProperty("recordId").GetInt32();
            Assert.Equal($"/api/suppliers/{recordId}", response.Headers.Location!.OriginalString);
            Assert.Equal("1st Class Auto Salvage", body.GetProperty("supplier").GetProperty("account").GetString());
            Assert.Contains(fixture.Quickbase.ForcedRefreshes, q => q.Where == $"{{3.EX.'{recordId}'}}");
        }

        [Fact]
        public async Task A_repeated_idempotency_key_returns_the_first_create_without_writing_again()
        {
            Reset(fixture);
            var token = await fixture.SeedSupplierEditorAsync();
            var key = Guid.NewGuid().ToString();

            var first = await SendAsync(fixture, HttpMethod.Post, "/api/suppliers", token, Supplier(), key);
            var second = await SendAsync(fixture, HttpMethod.Post, "/api/suppliers", token, Supplier(), key);

            Assert.Equal(HttpStatusCode.Created, first.StatusCode);
            Assert.Equal(HttpStatusCode.Created, second.StatusCode);
            Assert.Single(fixture.Writer.InsertsInto(SuppliersTable));
            Assert.Equal(
                (await first.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("recordId").GetInt32(),
                (await second.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("recordId").GetInt32());
        }

        [Fact]
        public async Task Field_errors_are_a_400_and_nothing_is_written()
        {
            Reset(fixture);
            var token = await fixture.SeedSupplierEditorAsync();

            var response = await SendAsync(fixture, HttpMethod.Post, "/api/suppliers", token, new { account = "", state = "Ontario" });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("invalid_supplier", await IdentitySpecFixture.ReadProblemReasonAsync(response));
            var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
            Assert.True(errors.TryGetProperty("account", out _));
            Assert.True(errors.TryGetProperty("state", out _));
            Assert.Empty(fixture.Writer.Inserts);
        }

        [Fact]
        public async Task Update_merges_on_the_route_record_id_and_leaves_groups_not_sent_alone()
        {
            Reset(fixture);
            var token = await fixture.SeedSupplierEditorAsync();

            var response = await SendAsync(fixture, HttpMethod.Put, "/api/suppliers/17511", token, Supplier());

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var update = Assert.Single(fixture.Writer.Updates);
            Assert.Equal(SuppliersTable, update.TableId);
            var row = update.Rows[0];
            Assert.Equal(17511, row[3]!.GetValue<int>());
            Assert.False(row[65]!.GetValue<bool>()); // yard group sent: unsent checkboxes uncheck
            Assert.Equal("", row[12]!.GetValue<string>()); // zip code not sent: cleared (top-level)
            Assert.DoesNotContain(84, row.Keys); // lead group not sent: untouched
            Assert.Equal(17511, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("recordId").GetInt32());
            Assert.Equal(5, fixture.Quickbase.ForcedRefreshes.Count); // detail + 4 per-supplier views
        }

        [Fact]
        public async Task Update_of_a_missing_supplier_is_a_404_and_nothing_is_written()
        {
            Reset(fixture);
            fixture.Quickbase.RespondWith(SupplierResponses.Empty);
            var token = await fixture.SeedSupplierEditorAsync();

            var response = await SendAsync(fixture, HttpMethod.Put, "/api/suppliers/424242", token, Supplier());

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Empty(fixture.Writer.Updates);
        }

        [Fact]
        public async Task Target_pricing_writes_only_its_five_stored_fields()
        {
            Reset(fixture);
            var token = await fixture.SeedSupplierEditorAsync();

            var response = await SendAsync(fixture, HttpMethod.Put, "/api/suppliers/17511/target-pricing-progress-rail", token, new
            {
                recordId = 9583, // ignored: the route's
                targetMaterial = "Crushed Cars",
                targetBreakEven = 210.5,
                targetOffer = 185,
                targetUom = "NT",
                trucksPerWeek = 3,
                targetFreightPerUom = 22,
                targetFreightCost = 1250,
                targetConsumerPrice = 257,
                priceInNetTons = 257,
                priceChangeFromPrior = 5,
            });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var row = Assert.Single(fixture.Writer.Updates).Rows[0];
            Assert.Equal([3, 336, 337, 339, 340, 341], row.Keys.Order());
            Assert.Equal(17511, row[3]!.GetValue<int>());
            Assert.Equal(185m, row[336]!.GetValue<decimal>());
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(17511, body.GetProperty("recordId").GetInt32());
            Assert.Equal(JsonValueKind.Object, body.GetProperty("targetPricingProgressRail").ValueKind);
        }

        [Fact]
        public async Task A_quickbase_refusal_is_a_502_with_a_correlation_id()
        {
            Reset(fixture);
            fixture.Writer.FailTable = SuppliersTable;
            var token = await fixture.SeedSupplierEditorAsync();

            var response = await SendAsync(fixture, HttpMethod.Put, "/api/suppliers/17511/target-pricing-progress-rail", token,
                new { targetOffer = 185, targetUom = "NT" });

            Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
            Assert.Equal("quickbase_write_failed", await IdentitySpecFixture.ReadProblemReasonAsync(response));
            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("correlationId", body);
            Assert.DoesNotContain("Simulated failure", body);
        }
    }

    public class Given_a_reader_without_supplier_editing(SuppliersSpecFixture fixture) : IClassFixture<SuppliersSpecFixture>
    {
        [Fact]
        public async Task Create_and_update_are_403_because_supplier_editing_is_targeted_and_off_for_them()
        {
            Reset(fixture);
            var token = await fixture.SeedScrapGoUserAsync(); // holds edit_all through its role, but isn't targeted

            var create = await SendAsync(fixture, HttpMethod.Post, "/api/suppliers", token, Supplier());
            var update = await SendAsync(fixture, HttpMethod.Put, "/api/suppliers/17511", token, Supplier());

            Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);
            Assert.Empty(fixture.Writer.Inserts);
            Assert.Empty(fixture.Writer.Updates);
        }
    }

    public class Given_an_external_editor_of_linked_suppliers(SuppliersSpecFixture fixture) : IClassFixture<SuppliersSpecFixture>
    {
        [Fact]
        public async Task Cannot_update_internal_target_pricing_for_a_linked_supplier()
        {
            Reset(fixture);
            var token = await fixture.SeedExternalSupplierEditorAsync(17511);

            var response = await SendAsync(fixture, HttpMethod.Put, "/api/suppliers/17511/target-pricing-progress-rail", token,
                new { targetOffer = 185, targetUom = "NT" });

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            Assert.Empty(fixture.Quickbase.Queries);
            Assert.Empty(fixture.Writer.Updates);
        }

        [Fact]
        public async Task Cannot_update_internal_supplier_fields_for_a_linked_supplier()
        {
            Reset(fixture);
            var token = await fixture.SeedExternalSupplierEditorAsync(17511);

            var response = await SendAsync(fixture, HttpMethod.Put, "/api/suppliers/17511", token, Supplier());

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            Assert.Empty(fixture.Quickbase.Queries);
            Assert.Empty(fixture.Writer.Updates);
        }

        [Fact]
        public async Task Cannot_create_suppliers()
        {
            Reset(fixture);
            var token = await fixture.SeedExternalSupplierEditorAsync(17511);

            var response = await SendAsync(fixture, HttpMethod.Post, "/api/suppliers", token, Supplier());

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            Assert.Empty(fixture.Writer.Inserts);
        }
    }
}
