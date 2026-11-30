// The supplier's Consumer Distances tab: consumers within a radius (Quickbase Distances
// table brxnbvefa), filtered, searched, sorted and paged in the API.
using Microsoft.Extensions.DependencyInjection;
using ScrapGo.Core.Modules.Suppliers.Application.Suppliers;
using ScrapGo.Core.Modules.Suppliers.Infrastructure.Quickbase;

namespace ScrapGo.Core.Modules.Suppliers.IntegrationTests.Suppliers;

public class ConsumerDistancesSpecs
{
    private const string Path = "/17511/consumer-distances";

    private const string SuppliersTableId = "bqrcgnatz";

    private const string DistancesTableId = "brxnbvefa";

    /// <summary>Supplier 17511's radius set, as in the mockup, nearest first (Quickbase sorts by 66).</summary>
    private const string MockupRows = """
        {
          "data": [
            { "3": { "value": 1274510 }, "8": { "value": 17511 }, "9": { "value": "1st Class Auto Salvage" }, "10": { "value": 88 },
              "11": { "value": "Trademark Metals Recycling" }, "42": { "value": "Ocala" }, "32": { "value": "FL" },
              "66": { "value": 56.8412 }, "30": { "value": 80.5487 }, "74": { "value": "Crushed Cars without Motors" }, "68": { "value": 12 },
              "77": { "value": [] }, "78": { "value": [] }, "71": { "value": [] }, "75": { "value": [] } },
            { "3": { "value": 1274511 }, "8": { "value": 17511 }, "9": { "value": "1st Class Auto Salvage" }, "10": { "value": 52 },
              "11": { "value": "Liberty Recycling" }, "42": { "value": "Tuscaloosa" }, "32": { "value": "AL" },
              "66": { "value": 401.17 }, "30": { "value": 470.02 }, "74": { "value": "Crushed Cars without Motors" }, "68": { "value": 12 },
              "77": { "value": ["235"] }, "78": { "value": ["NT"] }, "71": { "value": ["07-01-2026"] }, "75": { "value": ["SCRAPGO"] } },
            { "3": { "value": 1274513 }, "8": { "value": 17511 }, "9": { "value": "1st Class Auto Salvage" }, "10": { "value": 77 },
              "11": { "value": "Metal Recycling Services" }, "42": { "value": "Gastonia" }, "32": { "value": "NC" },
              "66": { "value": 451.88 }, "30": { "value": 521.06 }, "74": { "value": "Crushed Cars without Motors" }, "68": { "value": 12 },
              "77": { "value": "" }, "78": { "value": "" }, "71": { "value": null }, "75": { "value": null } },
            { "3": { "value": 1274512 }, "8": { "value": 17511 }, "9": { "value": "1st Class Auto Salvage" }, "10": { "value": 41 },
              "11": { "value": "Progress Rail" }, "42": { "value": "Albertville" }, "32": { "value": "AL" },
              "66": { "value": 475.96 }, "30": { "value": 580.91 }, "74": { "value": "Crushed Cars without Motors" }, "68": { "value": 12 },
              "77": { "value": ["257"] }, "78": { "value": ["NT"] }, "71": { "value": ["2026-08-01"] }, "75": { "value": ["SCRAPGO"] } },
            { "3": { "value": 1274514 }, "8": { "value": 17511 }, "9": { "value": "1st Class Auto Salvage" }, "10": { "value": 93 },
              "11": { "value": "Mt. Holly Metals" }, "42": { "value": "Mt. Holly" }, "32": { "value": "NC" },
              "66": { "value": 479.03 }, "30": { "value": 560.2 }, "74": { "value": "Crushed Cars without Motors" }, "68": { "value": 12 } }
          ],
          "fields": [],
          "metadata": { "numFields": 15, "numRecords": 5, "skip": 0, "totalRecords": 5 }
        }
        """;

    private static ConsumerDistanceDto Row(
        int id, string? consumer, string? city, string? state, decimal? haversine, decimal? distance, params ConsumerDistancePriceDto[] prices) =>
        new(id, id, consumer, city, state, haversine, distance, "Crushed Cars without Motors",
            prices.FirstOrDefault()?.BuyPrice, prices.FirstOrDefault()?.Uom, prices.FirstOrDefault()?.EffectiveDate, prices.FirstOrDefault()?.Po,
            prices);

    private static ConsumerDistancePriceDto Price(decimal? buy, string date, string uom = "NT", string po = "SCRAPGO") =>
        new(buy, uom, DateOnly.Parse(date), po);

    /// <summary>The mockup set as the API maps it.</summary>
    private static readonly IReadOnlyList<ConsumerDistanceDto> Rows =
    [
        Row(1, "Trademark Metals Recycling", "Ocala", "FL", 56.84m, 80.55m),
        Row(2, "Liberty Recycling", "Tuscaloosa", "AL", 401.17m, 470.02m, Price(235m, "2026-07-01")),
        Row(3, "Metal Recycling Services", "Gastonia", "NC", 451.88m, 521.06m),
        Row(4, "Progress Rail", "Albertville", "AL", 475.96m, 580.91m, Price(257m, "2026-08-01")),
        Row(5, "Mt. Holly Metals", "Mt. Holly", "NC", 479.03m, 560.20m),
    ];

    private static IReadOnlyList<int> Filter(ConsumerDistancesQuery query)
    {
        var validation = ConsumerDistanceFilter.Validate(query);
        Assert.Null(validation.Error);
        return [.. ConsumerDistanceFilter.Apply(Rows, validation.Criteria!).Page.Select(row => row.DistanceRecordId)];
    }

    public class Reading_the_price_lists
    {
        private static IReadOnlyList<string> MultiText(string json) =>
            DistancesTable.MultiText(json == "missing" ? null : JsonDocument.Parse(json).RootElement.Clone());

        [Theory]
        [InlineData("""["257"]""", new[] { "257" })]
        [InlineData("\"257\"", new[] { "257" })]
        [InlineData("\"257;235\"", new[] { "257", "235" })]
        [InlineData("\"257\\n 235 \"", new[] { "257", "235" })]
        [InlineData("""["257", "", " 235 "]""", new[] { "257", "235" })]
        [InlineData("[]", new string[0])]
        [InlineData("\"\"", new string[0])]
        [InlineData("null", new string[0])]
        [InlineData("missing", new string[0])]
        public void Multi_text_values_become_lists(string json, string[] expected) =>
            Assert.Equal(expected, MultiText(json));

        [Fact]
        public void Lists_of_different_lengths_keep_the_shortest_and_are_reported()
        {
            var reported = 0;

            var prices = ConsumerDistancePrices.Parse(["257", "235"], ["NT", "NT"], ["2026-08-01"], ["SCRAPGO", "SCRAPGO"], () => reported++);

            Assert.Equal(1, reported);
            Assert.Equal([new ConsumerDistancePriceDto(257m, "NT", new DateOnly(2026, 8, 1), "SCRAPGO")], prices);
        }

        [Fact]
        public void Prices_are_newest_first_with_undated_last()
        {
            var prices = ConsumerDistancePrices.Parse(
                ["1", "2", "3"], ["NT", "GT", "LB"], ["07-01-2026", "", "2026-08-01"], ["A", "B", "C"]);

            Assert.Equal([3m, 1m, 2m], prices.Select(price => price.BuyPrice));
        }

        [Fact]
        public void Equal_lists_are_not_reported()
        {
            var reported = 0;

            ConsumerDistancePrices.Parse([], [], [], [], () => reported++);

            Assert.Equal(0, reported);
        }

        [Theory]
        [InlineData("$1,250.00", "1250.00")]
        [InlineData("257", "257")]
        [InlineData(" 235.004 ", "235.00")]
        [InlineData("n/a", null)]
        [InlineData("", null)]
        public void Prices_are_parsed(string text, string? expected) =>
            Assert.Equal(expected is null ? null : decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), ConsumerDistancePrices.ParsePrice(text));

        [Theory]
        [InlineData("2026-08-01")]
        [InlineData("08-01-2026")]
        [InlineData("8/1/2026")]
        public void Dates_are_parsed(string text) =>
            Assert.Equal(new DateOnly(2026, 8, 1), ConsumerDistancePrices.ParseDate(text));

        [Fact]
        public void An_unreadable_date_is_null() => Assert.Null(ConsumerDistancePrices.ParseDate("August"));
    }

    public class Filtering
    {
        [Fact]
        public void Without_filters_every_row_is_returned_nearest_first() =>
            Assert.Equal([1, 2, 3, 4, 5], Filter(new()));

        [Theory]
        [InlineData("holly", new[] { 5 })]
        [InlineData("HOLLY", new[] { 5 })]
        [InlineData("scrapgo", new[] { 2, 4 })]
        [InlineData("257", new[] { 4 })]
        [InlineData("08-01-2026", new[] { 4 })]
        [InlineData("2026-07-01", new[] { 2 })]
        [InlineData("nc", new[] { 3, 5 })]
        [InlineData("crushed", new[] { 1, 2, 3, 4, 5 })]
        public void Search_matches_any_column(string search, int[] expected) =>
            Assert.Equal(expected, Filter(new(Search: search)));

        [Fact]
        public void Consumer_is_contains() => Assert.Equal([1, 2, 3], Filter(new(Consumer: "recycl")));

        [Fact]
        public void City_accepts_a_comma_list() => Assert.Equal([1, 5], Filter(new(City: "ocala, holly")));

        [Fact]
        public void State_is_an_exact_comma_list() => Assert.Equal([1, 2, 4], Filter(new(State: "fl,AL")));

        [Fact]
        public void Haversine_range_is_inclusive() =>
            Assert.Equal([3, 4], Filter(new(MinHaversine: 451.88m, MaxHaversine: 475.96m)));

        [Fact]
        public void Road_distance_range_is_inclusive() =>
            Assert.Equal([1], Filter(new(MaxDistance: 80.55m)));

        [Fact]
        public void A_buy_price_bound_leaves_out_rows_without_a_price() =>
            Assert.Equal([2, 4], Filter(new(MinBuyPrice: 0m)));

        [Fact]
        public void Buy_price_range() => Assert.Equal([4], Filter(new(MinBuyPrice: 250m, MaxBuyPrice: 300m)));

        [Fact]
        public void Uom_matches_any_price() => Assert.Equal([2, 4], Filter(new(Uom: "nt")));

        [Fact]
        public void Effective_date_range() =>
            Assert.Equal([4], Filter(new(EffectiveFrom: new DateOnly(2026, 7, 15), EffectiveTo: new DateOnly(2026, 8, 1))));

        [Fact]
        public void Po_is_contains() => Assert.Equal([2, 4], Filter(new(Po: "scrap")));

        [Theory]
        [InlineData(true, new[] { 2, 4 })]
        [InlineData(false, new[] { 1, 3, 5 })]
        public void Has_price(bool hasPrice, int[] expected) => Assert.Equal(expected, Filter(new(HasPrice: hasPrice)));

        [Fact]
        public void Filters_combine() =>
            Assert.Equal([2], Filter(new(State: "AL", MaxHaversine: 450m, HasPrice: true)));

        [Theory]
        [InlineData("asc", new[] { 2, 4, 1, 3, 5 })]
        [InlineData("desc", new[] { 4, 2, 1, 3, 5 })]
        public void Rows_without_a_price_sort_last_both_ways(string direction, int[] expected) =>
            Assert.Equal(expected, Filter(new(SortBy: "buyPrice", SortDir: direction)));

        [Fact]
        public void Sorts_by_text_ignoring_case() =>
            Assert.Equal([1, 4, 5, 3, 2], Filter(new(SortBy: "ConsumerAccount", SortDir: "DESC")));

        [Fact]
        public void Pages()
        {
            var validation = ConsumerDistanceFilter.Validate(new(Page: 2, PageSize: 2));
            var (count, page) = ConsumerDistanceFilter.Apply(Rows, validation.Criteria!);

            Assert.Equal(5, count);
            Assert.Equal([3, 4], page.Select(row => row.DistanceRecordId));
        }

        [Theory]
        [InlineData("minHaversine")]
        [InlineData("minDistance")]
        [InlineData("minBuyPrice")]
        [InlineData("effectiveFrom")]
        [InlineData("sortBy")]
        [InlineData("sortDir")]
        [InlineData("page")]
        [InlineData("pageSize")]
        [InlineData("radius")]
        [InlineData("radiusBasis")]
        public void An_invalid_value_names_its_parameter(string parameter)
        {
            ConsumerDistancesQuery query = parameter switch
            {
                "minHaversine" => new(MinHaversine: 10, MaxHaversine: 5),
                "minDistance" => new(MinDistance: 10, MaxDistance: 5),
                "minBuyPrice" => new(MinBuyPrice: 10, MaxBuyPrice: 5),
                "effectiveFrom" => new(EffectiveFrom: new DateOnly(2026, 9, 1), EffectiveTo: new DateOnly(2026, 8, 1)),
                "sortBy" => new(SortBy: "weight"),
                "sortDir" => new(SortDir: "up"),
                "page" => new(Page: 0),
                "pageSize" => new(PageSize: 501),
                "radius" => new(Radius: 3001),
                _ => new(RadiusBasis: "flight"),
            };

            var validation = ConsumerDistanceFilter.Validate(query);

            Assert.Null(validation.Criteria);
            Assert.StartsWith(parameter, validation.Error);
        }

        [Fact]
        public void Filter_options_list_the_values_in_the_set()
        {
            var options = ConsumerDistanceFilter.Options(17511, 500, RadiusBasis.Haversine, Rows, new("Quickbase", DateTimeOffset.UnixEpoch));

            Assert.Equal(["AL", "FL", "NC"], options.States);
            Assert.Equal(["Albertville", "Gastonia", "Mt. Holly", "Ocala", "Tuscaloosa"], options.Cities);
            Assert.Equal(["Crushed Cars without Motors"], options.Materials);
            Assert.Equal(["NT"], options.Uoms);
            Assert.Equal(["SCRAPGO"], options.Pos);
            Assert.Equal(new NumberRange(56.84m, 479.03m), options.HaversineMiles);
            Assert.Equal(new NumberRange(80.55m, 580.91m), options.DistanceMiles);
            Assert.Equal(new NumberRange(235m, 257m), options.BuyPrice);
            Assert.Equal(new DateRange(new DateOnly(2026, 7, 1), new DateOnly(2026, 8, 1)), options.EffectiveDate);
            Assert.Equal(2, options.WithPriceCount);
            Assert.Equal(3, options.WithoutPriceCount);
        }

        [Fact]
        public void Filter_options_of_an_empty_set_have_no_ranges()
        {
            var options = ConsumerDistanceFilter.Options(17511, 500, RadiusBasis.Haversine, [], new("Quickbase", DateTimeOffset.UnixEpoch));

            Assert.Empty(options.States);
            Assert.Null(options.HaversineMiles);
            Assert.Null(options.EffectiveDate);
        }
    }

    public class The_radius_query
    {
        [Fact]
        public void Uses_haversine_miles_by_default() =>
            Assert.Equal("{8.EX.'17511'}AND{66.GT.0}AND{66.LTE.500}", DistancesTable.WithinRadius(17511, 500, RadiusBasis.Haversine));

        [Fact]
        public void Uses_road_miles_for_route() =>
            Assert.Equal("{8.EX.'17511'}AND{30.GT.0}AND{30.LTE.250}", DistancesTable.WithinRadius(17511, 250, RadiusBasis.Route));
    }

    public class Given_a_supplier_reader(SuppliersSpecFixture fixture) : IClassFixture<SuppliersSpecFixture>
    {
        private void RespondWithMockup(string distances = MockupRows) =>
            fixture.Quickbase.RespondWith(query => query.TableId == SuppliersTableId ? SupplierResponses.FirstClassAutoSalvage : distances);

        private async Task<JsonElement> GetAsync(string token, string query = "")
        {
            var response = await fixture.SendAsync(HttpMethod.Get, SuppliersSpecFixture.SuppliersPath(Path + query), token);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return await response.Content.ReadFromJsonAsync<JsonElement>();
        }

        private static JsonElement Item(JsonElement body, string consumer) =>
            body.GetProperty("items").EnumerateArray().Single(item => item.GetProperty("consumerAccount").GetString() == consumer);

        [Fact]
        public async Task Returns_the_consumers_within_five_hundred_haversine_miles_nearest_first()
        {
            var token = await fixture.SeedSupplierReaderAsync();
            RespondWithMockup();
            var before = fixture.Quickbase.Queries.Count;

            var body = await GetAsync(token);

            var query = fixture.Quickbase.Queries.Skip(before).Single(q => q.TableId == DistancesTableId);
            Assert.Equal([3, 8, 9, 10, 11, 42, 32, 66, 30, 74, 68, 77, 78, 71, 75], query.Select);
            Assert.Equal("{8.EX.'17511'}AND{66.GT.0}AND{66.LTE.500}", query.Where);
            Assert.Equal([new QuickbaseSort(66)], query.SortBy);
            Assert.Equal((0, 1000), (query.Skip, query.Top));

            Assert.Equal(17511, body.GetProperty("relatedSupplierId").GetInt32());
            Assert.Equal("1st Class Auto Salvage", body.GetProperty("supplierAccount").GetString());
            Assert.Equal(500, body.GetProperty("radiusMiles").GetInt32());
            Assert.Equal("haversine", body.GetProperty("radiusBasis").GetString());
            Assert.Equal(5, body.GetProperty("totalConsumers").GetInt32());
            Assert.Equal(5, body.GetProperty("filteredCount").GetInt32());
            Assert.Equal(1, body.GetProperty("page").GetInt32());
            Assert.Equal(50, body.GetProperty("pageSize").GetInt32());
            Assert.Equal(
                ["Trademark Metals Recycling", "Liberty Recycling", "Metal Recycling Services", "Progress Rail", "Mt. Holly Metals"],
                body.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("consumerAccount").GetString()));

            var trademark = Item(body, "Trademark Metals Recycling");
            Assert.Equal(1274510, trademark.GetProperty("distanceRecordId").GetInt32());
            Assert.Equal(88, trademark.GetProperty("relatedConsumer").GetInt32());
            Assert.Equal("Ocala", trademark.GetProperty("city").GetString());
            Assert.Equal("FL", trademark.GetProperty("state").GetString());
            Assert.Equal(56.84m, trademark.GetProperty("haversineMiles").GetDecimal());
            Assert.Equal(80.55m, trademark.GetProperty("distanceMiles").GetDecimal());
            Assert.Equal(JsonValueKind.Null, trademark.GetProperty("buyPrice").ValueKind);
            Assert.Equal(JsonValueKind.Null, trademark.GetProperty("effectiveDate").ValueKind);
            Assert.Empty(trademark.GetProperty("prices").EnumerateArray());

            // Beyond 500 road miles but within 500 straight-line miles: included.
            var metal = Item(body, "Metal Recycling Services");
            Assert.Equal(451.88m, metal.GetProperty("haversineMiles").GetDecimal());
            Assert.Equal(521.06m, metal.GetProperty("distanceMiles").GetDecimal());

            var progressRail = Item(body, "Progress Rail");
            Assert.Equal("Crushed Cars without Motors", progressRail.GetProperty("material").GetString());
            Assert.Equal(257.00m, progressRail.GetProperty("buyPrice").GetDecimal());
            Assert.Equal("NT", progressRail.GetProperty("uom").GetString());
            Assert.Equal("2026-08-01", progressRail.GetProperty("effectiveDate").GetString());
            Assert.Equal("SCRAPGO", progressRail.GetProperty("po").GetString());
            var price = progressRail.GetProperty("prices").EnumerateArray().Single();
            Assert.Equal(257.00m, price.GetProperty("buyPrice").GetDecimal());
            Assert.Equal("2026-08-01", price.GetProperty("effectiveDate").GetString());

            var liberty = Item(body, "Liberty Recycling");
            Assert.Equal(235.00m, liberty.GetProperty("buyPrice").GetDecimal());
            Assert.Equal("2026-07-01", liberty.GetProperty("effectiveDate").GetString());
            Assert.Equal("SCRAPGO", liberty.GetProperty("po").GetString());
        }

        [Fact]
        public async Task Filters_sort_and_page_in_the_api()
        {
            var token = await fixture.SeedSupplierReaderAsync();
            RespondWithMockup();

            var body = await GetAsync(token, "?state=AL,NC&sortBy=buyPrice&sortDir=desc&page=1&pageSize=2");

            Assert.Equal(5, body.GetProperty("totalConsumers").GetInt32());
            Assert.Equal(4, body.GetProperty("filteredCount").GetInt32());
            Assert.Equal(
                ["Progress Rail", "Liberty Recycling"],
                body.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("consumerAccount").GetString()));
        }

        [Fact]
        public async Task Route_basis_uses_road_miles_in_the_query()
        {
            var token = await fixture.SeedSupplierReaderAsync();
            RespondWithMockup();
            var before = fixture.Quickbase.Queries.Count;

            var body = await GetAsync(token, "?radius=600&radiusBasis=route");

            var query = fixture.Quickbase.Queries.Skip(before).Single(q => q.TableId == DistancesTableId);
            Assert.Equal("{8.EX.'17511'}AND{30.GT.0}AND{30.LTE.600}", query.Where);
            Assert.Equal([new QuickbaseSort(30)], query.SortBy);
            Assert.Equal("route", body.GetProperty("radiusBasis").GetString());
            Assert.Equal(600, body.GetProperty("radiusMiles").GetInt32());
        }

        [Fact]
        public async Task A_supplier_without_distance_rows_gets_an_empty_list_not_four_hundred_four()
        {
            var token = await fixture.SeedSupplierReaderAsync();
            RespondWithMockup(SupplierResponses.Empty);

            var body = await GetAsync(token);

            Assert.Equal(0, body.GetProperty("totalConsumers").GetInt32());
            Assert.Empty(body.GetProperty("items").EnumerateArray());
            Assert.Equal("1st Class Auto Salvage", body.GetProperty("supplierAccount").GetString());
        }

        [Theory]
        [InlineData("?minBuyPrice=300&maxBuyPrice=200", "minBuyPrice")]
        [InlineData("?sortBy=weight", "sortBy")]
        [InlineData("?radius=0", "radius")]
        [InlineData("?pageSize=1000", "pageSize")]
        public async Task An_invalid_parameter_is_four_hundred_naming_it_and_no_query_runs(string query, string parameter)
        {
            var token = await fixture.SeedSupplierReaderAsync();
            var before = fixture.Quickbase.Queries.Count;

            var response = await fixture.SendAsync(HttpMethod.Get, SuppliersSpecFixture.SuppliersPath(Path + query), token);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.Equal("invalid_query", problem.RootElement.GetProperty("reason").GetString());
            Assert.StartsWith(parameter, problem.RootElement.GetProperty("detail").GetString());
            Assert.Equal(before, fixture.Quickbase.Queries.Count);
        }

        [Fact]
        public async Task A_malformed_number_is_four_hundred()
        {
            var token = await fixture.SeedSupplierReaderAsync();

            var response = await fixture.SendAsync(HttpMethod.Get, SuppliersSpecFixture.SuppliersPath(Path + "?minHaversine=far"), token);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Contains("minHaversine", await response.Content.ReadAsStringAsync());
        }

        [Fact]
        public async Task An_unknown_supplier_is_four_hundred_four_and_distances_are_not_queried()
        {
            var token = await fixture.SeedSupplierReaderAsync();
            fixture.Quickbase.RespondWith(SupplierResponses.Empty);
            var before = fixture.Quickbase.Queries.Count;

            var response = await fixture.SendAsync(HttpMethod.Get, SuppliersSpecFixture.SuppliersPath(Path), token);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.DoesNotContain(fixture.Quickbase.Queries.Skip(before), q => q.TableId == DistancesTableId);
        }

        [Fact]
        public async Task Quickbase_down_is_five_hundred_two()
        {
            var token = await fixture.SeedSupplierReaderAsync();
            fixture.Quickbase.RespondWith(query => query.TableId == SuppliersTableId
                ? SupplierResponses.FirstClassAutoSalvage
                : throw new QuickbaseApiException("Quickbase is down.", 503));

            var response = await fixture.SendAsync(HttpMethod.Get, SuppliersSpecFixture.SuppliersPath(Path), token);

            Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        }

        [Fact]
        public async Task Filter_options_come_from_the_same_query_as_the_list()
        {
            var token = await fixture.SeedSupplierReaderAsync();
            RespondWithMockup();
            var before = fixture.Quickbase.Queries.Count;

            await GetAsync(token);
            var response = await fixture.SendAsync(HttpMethod.Get, SuppliersSpecFixture.SuppliersPath(Path + "/filter-options"), token);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var queries = fixture.Quickbase.Queries.Skip(before).Where(q => q.TableId == DistancesTableId).ToList();
            Assert.Equal(2, queries.Count);
            // Equal queries (the cache key is their canonical JSON) share one cache entry.
            Assert.Equal(queries[0].Select, queries[1].Select);
            Assert.Equal(queries[0].SortBy, queries[1].SortBy);
            Assert.Equal(queries[0] with { Select = null, SortBy = null }, queries[1] with { Select = null, SortBy = null });

            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(["AL", "FL", "NC"], body.GetProperty("states").EnumerateArray().Select(value => value.GetString()));
            Assert.Equal(56.84m, body.GetProperty("haversineMiles").GetProperty("min").GetDecimal());
            Assert.Equal(580.91m, body.GetProperty("distanceMiles").GetProperty("max").GetDecimal());
            Assert.Equal("2026-07-01", body.GetProperty("effectiveDate").GetProperty("min").GetString());
            Assert.Equal(2, body.GetProperty("withPriceCount").GetInt32());
            Assert.Equal(3, body.GetProperty("withoutPriceCount").GetInt32());
        }

        [Fact]
        public async Task Filter_options_check_the_radius()
        {
            var token = await fixture.SeedSupplierReaderAsync();

            var response = await fixture.SendAsync(HttpMethod.Get, SuppliersSpecFixture.SuppliersPath(Path + "/filter-options?radiusBasis=air"), token);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("invalid_query", await IdentitySpecFixture.ReadProblemReasonAsync(response));
        }

        [Theory]
        [InlineData("sortBy", 10)]
        [InlineData("sortDir", 2)]
        [InlineData("radiusBasis", 2)]
        public void Swagger_offers_the_choices_as_a_pick_list(string parameter, int count)
        {
            var document = fixture.Services.GetRequiredService<Swashbuckle.AspNetCore.Swagger.ISwaggerProvider>().GetSwagger("v1");

            var operation = document.Paths["/api/suppliers/{recordId}/consumer-distances"].Operations![HttpMethod.Get];
            var schema = operation.Parameters!.Single(p => p.Name == parameter).Schema!;
            Assert.Equal(count, schema.Enum!.Count);
        }
    }

    public class Given_an_external_supplier_user(SuppliersSpecFixture fixture) : IClassFixture<SuppliersSpecFixture>
    {
        [Fact]
        public async Task A_supplier_outside_their_scope_is_four_hundred_four_without_a_query()
        {
            var token = await fixture.SeedExternalSupplierUserAsync(9583);
            var before = fixture.Quickbase.Queries.Count;

            var response = await fixture.SendAsync(HttpMethod.Get, SuppliersSpecFixture.SuppliersPath(Path), token);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Equal(before, fixture.Quickbase.Queries.Count);
        }
    }

    public class Given_a_caller_without_supplier_access(SuppliersSpecFixture fixture) : IClassFixture<SuppliersSpecFixture>
    {
        [Fact]
        public async Task Gets_four_hundred_three_and_no_query_runs()
        {
            var token = fixture.CreateToken((await fixture.SeedUserAsync()).Uid);

            var response = await fixture.SendAsync(HttpMethod.Get, SuppliersSpecFixture.SuppliersPath(Path), token);

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
    }
}
