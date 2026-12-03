// POST /api/suppliers/{recordId}/deals: a supplier submits a deal (Quickbase Deal Opportunity).
using System.Net.Http.Headers;
using Microsoft.Extensions.DependencyInjection;

namespace ScrapGo.Core.Modules.Suppliers.IntegrationTests.Deals;

public class DealSubmissionSpecs
{
    private const string DealTable = "br8c2fswd";

    private const string InventoryTable = "bscpxjrw3";

    private static string NextWeek => DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7)).ToString("yyyy-MM-dd");

    private static object Form() => new
    {
        materialType = "CRUSHED_CARS_NO_MOTORS",
        quantityText = "20 NT",
        packaging = "CRUSHED_FLATTENED",
        readyToShipBy = NextWeek,
        askingPriceText = "$195/NT",
        notes = "Gate code 4411, forklift on site",
        supplierId = 9583, // ignored: the supplier is the route's
    };

    private static async Task<HttpResponseMessage> PostAsync(
        SuppliersSpecFixture fixture, string token, int supplier = 17511, object? body = null, string? idempotencyKey = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/suppliers/{supplier}/deals")
        {
            Headers = { Authorization = new AuthenticationHeaderValue("Bearer", token) },
            Content = JsonContent.Create(body ?? Form()),
        };
        if (idempotencyKey is not null)
        {
            request.Headers.Add("Idempotency-Key", idempotencyKey);
        }

        return await fixture.Client.SendAsync(request);
    }

    public class Given_a_linked_supplier_user(SuppliersSpecFixture fixture) : IClassFixture<SuppliersSpecFixture>
    {
        [Fact]
        public async Task Creates_the_deal_for_the_route_supplier_and_its_inventory_line()
        {
            fixture.Writer.Reset();
            var token = await fixture.SeedExternalSupplierUserAsync(17511);

            var response = await PostAsync(fixture, token);

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var deal = Assert.Single(fixture.Writer.InsertsInto(DealTable));
            Assert.Equal(17511, deal.Rows[0][34]!.GetValue<int>()); // the route's, not the body's 9583
            Assert.Equal("""["Crushed Cars WITHOUT Motors"]""", deal.Rows[0][22]!.ToJsonString());
            Assert.Equal([3, 62, 35, 59, 56, 30], deal.FieldsToReturn);
            Assert.StartsWith("{34.EX.'17511'}AND{16.CT.'srv-", deal.DuplicateCheck);

            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            var dealRecordId = body.GetProperty("dealRecordId").GetInt32();
            Assert.Equal($"/api/suppliers/17511/deals/{dealRecordId}", response.Headers.Location!.OriginalString);
            Assert.Equal("1st Class Auto Salvage-Crushed Cars WITHOUT Motors-12-02-2026", body.GetProperty("dealId").GetString());
            Assert.Equal("Deal Uploaded", body.GetProperty("status").GetString());
            Assert.True(body.GetProperty("inventoryLineCreated").GetBoolean());
            Assert.Equal("Thanks! Your deal was submitted. We'll get you an offer shortly.", body.GetProperty("message").GetString());

            var line = Assert.Single(fixture.Writer.InsertsInto(InventoryTable));
            Assert.Equal(dealRecordId, line.Rows[0][11]!.GetValue<int>());
            Assert.Equal(20m, line.Rows[0][7]!.GetValue<decimal>());
            Assert.Equal("NT", line.Rows[0][8]!.GetValue<string>());

            // Agent status is re-read once the inventory line exists.
            Assert.Contains(fixture.Quickbase.Queries, q => q.TableId == DealTable && q.Where == $"{{3.EX.'{dealRecordId}'}}");
        }

        [Fact]
        public async Task A_repeated_idempotency_key_returns_the_first_deal_without_writing_again()
        {
            fixture.Writer.Reset();
            var token = await fixture.SeedExternalSupplierUserAsync(17511);
            var key = Guid.NewGuid().ToString();

            var first = await PostAsync(fixture, token, idempotencyKey: key);
            var second = await PostAsync(fixture, token, idempotencyKey: key);

            Assert.Equal(HttpStatusCode.Created, second.StatusCode);
            Assert.Equal(await first.Content.ReadAsStringAsync(), await second.Content.ReadAsStringAsync());
            Assert.Single(fixture.Writer.InsertsInto(DealTable));
            Assert.Contains($"Idempotency key: {key}", fixture.Writer.InsertsInto(DealTable)[0].Rows[0][16]!.GetValue<string>());
        }

        [Fact]
        public async Task A_key_still_being_written_is_four_hundred_nine()
        {
            var token = await fixture.SeedExternalSupplierUserAsync(17511);
            var key = Guid.NewGuid().ToString();
            fixture.Idempotency.Entries[("deal:17511", key)] = null; // claimed, not completed

            var response = await PostAsync(fixture, token, idempotencyKey: key);

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.Equal("submission_in_progress", await IdentitySpecFixture.ReadProblemReasonAsync(response));
        }

        [Fact]
        public async Task A_malformed_idempotency_key_is_a_field_error()
        {
            var token = await fixture.SeedExternalSupplierUserAsync(17511);

            var response = await PostAsync(fixture, token, idempotencyKey: "not a key!");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.True((await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").TryGetProperty("Idempotency-Key", out _));
        }

        [Fact]
        public async Task Field_errors_are_four_hundred_keyed_by_property_and_nothing_is_written()
        {
            fixture.Writer.Reset();
            var token = await fixture.SeedExternalSupplierUserAsync(17511);

            var response = await PostAsync(fixture, token, body: new
            {
                materialType = "OTHER",
                quantityText = "a truckload",
                packaging = "BOXED",
                readyToShipBy = "2020-01-01",
            });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("invalid_deal", body.GetProperty("reason").GetString());
            Assert.Equal(
                ["materialTypeOther", "quantityText", "readyToShipBy"],
                body.GetProperty("errors").EnumerateObject().Select(e => e.Name).Order());
            Assert.Empty(fixture.Writer.Inserts);
        }

        [Fact]
        public async Task A_failed_inventory_line_still_returns_the_deal()
        {
            fixture.Writer.Reset();
            fixture.Writer.FailTable = InventoryTable;
            var token = await fixture.SeedExternalSupplierUserAsync(17511);

            var response = await PostAsync(fixture, token);

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.False(body.GetProperty("inventoryLineCreated").GetBoolean());
            Assert.Equal("No Quantity Entered", body.GetProperty("agentStatus").GetString());
            fixture.Writer.Reset();
        }

        [Fact]
        public async Task A_refused_deal_is_five_hundred_two_without_quickbases_words_and_frees_the_key()
        {
            fixture.Writer.Reset();
            fixture.Writer.FailTable = DealTable;
            fixture.Writer.Failure = new QuickbaseWriteException(
                "Quickbase insert into table 'br8c2fswd' reported 1 line error(s)", 207, ["row 1: Incompatible value for field Material Type"]);
            var token = await fixture.SeedExternalSupplierUserAsync(17511);
            var key = Guid.NewGuid().ToString();

            var response = await PostAsync(fixture, token, idempotencyKey: key);

            Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
            var text = await response.Content.ReadAsStringAsync();
            Assert.Equal("quickbase_write_failed", JsonDocument.Parse(text).RootElement.GetProperty("reason").GetString());
            Assert.True(JsonDocument.Parse(text).RootElement.TryGetProperty("correlationId", out _));
            Assert.DoesNotContain("Incompatible", text);
            Assert.False(fixture.Idempotency.Entries.ContainsKey(("deal:17511", key)));
            Assert.Empty(fixture.Writer.InsertsInto(InventoryTable));
            fixture.Writer.Reset();
        }
    }

    public class Given_a_user_outside_the_suppliers_scope(SuppliersSpecFixture fixture) : IClassFixture<SuppliersSpecFixture>
    {
        [Fact]
        public async Task Is_four_hundred_four_and_nothing_is_written()
        {
            fixture.Writer.Reset();
            var token = await fixture.SeedExternalSupplierUserAsync(9583);

            var response = await PostAsync(fixture, token, supplier: 17511);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Empty(fixture.Writer.Inserts);
        }
    }

    public class Given_a_caller_without_the_permission(SuppliersSpecFixture fixture) : IClassFixture<SuppliersSpecFixture>
    {
        [Fact]
        public async Task Is_four_hundred_three()
        {
            var token = fixture.CreateToken((await fixture.SeedUserAsync()).Uid);

            var response = await PostAsync(fixture, token);

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
    }

    public class Given_internal_staff(SuppliersSpecFixture fixture) : IClassFixture<SuppliersSpecFixture>
    {
        [Fact]
        public async Task Can_submit_for_any_supplier()
        {
            fixture.Writer.Reset();
            var token = await fixture.SeedScrapGoUserAsync();

            var response = await PostAsync(fixture, token, supplier: 9583);

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            Assert.Equal(9583, Assert.Single(fixture.Writer.InsertsInto(DealTable)).Rows[0][34]!.GetValue<int>());
        }

        [Fact]
        public async Task The_form_options_list_codes_and_labels_in_order()
        {
            var token = await fixture.SeedScrapGoUserAsync();

            var response = await fixture.SendAsync(HttpMethod.Get, "/api/suppliers/deals/options", token);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            var materials = body.GetProperty("materialTypes").EnumerateArray().ToList();
            Assert.Equal("CRUSHED_CARS_NO_MOTORS", materials[0].GetProperty("code").GetString());
            Assert.Equal("Crushed Cars w/o Motors", materials[0].GetProperty("label").GetString());
            Assert.False(materials.Single(m => m.GetProperty("code").GetString() == "CAST_IRON_MOTORS").GetProperty("available").GetBoolean());
            Assert.True(materials.Single(m => m.GetProperty("code").GetString() == "OTHER").GetProperty("requiresOtherText").GetBoolean());
            Assert.Equal(
                ["NT", "GT", "MT", "LBS", "PIECES"],
                body.GetProperty("units").EnumerateArray().Select(u => u.GetProperty("code").GetString()));
        }

        [Fact]
        public void Swagger_documents_the_endpoint()
        {
            var document = fixture.Services.GetRequiredService<Swashbuckle.AspNetCore.Swagger.ISwaggerProvider>().GetSwagger("v1");

            Assert.True(document.Paths["/api/suppliers/{recordId}/deals"].Operations!.ContainsKey(HttpMethod.Post));
        }
    }
}
