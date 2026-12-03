// Quickbase inserts (POST /v1/records): an insert isn't idempotent, so only what is
// safe is retried, and a 2xx with line errors is still a failure.
namespace ScrapGo.Core.Modules.QuickbaseEngine.IntegrationTests.Writes;

public class RecordWriterSpecs
{
    private const string Table = "br8c2fswd";

    private const string EmptyResult = """{"data":[],"fields":[],"metadata":{"totalRecords":0,"numRecords":0,"numFields":1,"skip":0}}""";

    private static QuickbaseInsert Insert(string? duplicateCheck = "{16.CT.'key-1'}") =>
        new(
            Table,
            [new Dictionary<int, JsonNode?> { [34] = 17511, [22] = new JsonArray("Crushed Cars WITHOUT Motors"), [25] = 20m }],
            [3, 62],
            duplicateCheck);

    public class Inserting(QueryCacheSpecFixture fixture) : IClassFixture<QueryCacheSpecFixture>, IAsyncLifetime
    {
        public Task InitializeAsync()
        {
            fixture.Writes.Reset();
            fixture.Quickbase.FailWith = null;
            fixture.Quickbase.RespondWith = null;
            fixture.User.IsActive = true;
            return Task.CompletedTask;
        }

        public Task DisposeAsync() => Task.CompletedTask;

        [Fact]
        public async Task Posts_the_rows_as_quickbase_values_and_returns_the_created_record()
        {
            fixture.Writes.Then(HttpStatusCode.OK, FakeQuickbaseWriteApi.Created(1234));

            var result = await fixture.InsertAsync(Insert());

            var request = Assert.Single(fixture.Writes.Requests);
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.EndsWith("/v1/records", request.Uri.AbsolutePath);
            Assert.Equal(QueryCacheSpecFixture.Realm, request.Headers["QB-Realm-Hostname"]);
            Assert.True(JsonNode.DeepEquals(
                JsonNode.Parse("""{"to":"br8c2fswd","data":[{"22":{"value":["Crushed Cars WITHOUT Motors"]},"25":{"value":20},"34":{"value":17511}}],"fieldsToReturn":[3,62]}"""),
                JsonNode.Parse(request.Body!)));

            Assert.Equal([1234], result.CreatedRecordIds);
            Assert.Equal("Deal-1234", result.Records[0][62]!.GetValue<string>());
            Assert.False(result.FoundByDuplicateCheck);
        }

        [Fact]
        public async Task A_success_status_with_line_errors_is_a_failure()
        {
            fixture.Writes.Then(
                HttpStatusCode.MultiStatus,
                """{"data":[],"metadata":{"createdRecordIds":[],"lineErrors":{"1":["Incompatible value for field with ID \"22\"."]},"totalNumberOfRecordsProcessed":1}}""");

            var ex = await Assert.ThrowsAsync<QuickbaseWriteException>(() => fixture.InsertAsync(Insert()));

            Assert.Equal(207, ex.StatusCode);
            Assert.Equal(["row 1: Incompatible value for field with ID \"22\"."], ex.LineErrors);
            Assert.Single(fixture.Writes.Requests);
        }

        [Fact]
        public async Task A_success_that_created_nothing_is_a_failure()
        {
            fixture.Writes.Then(HttpStatusCode.OK, """{"data":[],"metadata":{"createdRecordIds":[],"lineErrors":{}}}""");

            await Assert.ThrowsAsync<QuickbaseWriteException>(() => fixture.InsertAsync(Insert()));
        }

        [Fact]
        public async Task A_rate_limit_is_retried_after_retry_after()
        {
            fixture.Writes.Then(HttpStatusCode.TooManyRequests, retryAfter: TimeSpan.FromMilliseconds(10));
            fixture.Writes.Then(HttpStatusCode.OK, FakeQuickbaseWriteApi.Created(55));

            var result = await fixture.InsertAsync(Insert());

            Assert.Equal([55], result.CreatedRecordIds);
            Assert.Equal(2, fixture.Writes.Requests.Count);
        }

        [Fact]
        public async Task A_rate_limit_longer_than_the_cap_fails_without_waiting()
        {
            fixture.Writes.Then(HttpStatusCode.TooManyRequests, retryAfter: TimeSpan.FromMinutes(10));

            var ex = await Assert.ThrowsAsync<QuickbaseWriteException>(() => fixture.InsertAsync(Insert()));

            Assert.Equal(429, ex.StatusCode);
            Assert.Single(fixture.Writes.Requests);
        }

        [Fact]
        public async Task Rate_limits_give_up_after_three_attempts()
        {
            for (var i = 0; i < 3; i++)
            {
                fixture.Writes.Then(HttpStatusCode.TooManyRequests, retryAfter: TimeSpan.FromMilliseconds(1));
            }

            await Assert.ThrowsAsync<QuickbaseWriteException>(() => fixture.InsertAsync(Insert()));
            Assert.Equal(3, fixture.Writes.Requests.Count);
        }

        [Fact]
        public async Task A_server_error_after_the_record_was_created_returns_it_without_a_second_insert()
        {
            fixture.Writes.Then(HttpStatusCode.ServiceUnavailable);
            var readsBefore = fixture.Quickbase.Requests.Count;

            var result = await fixture.InsertAsync(Insert());

            Assert.Single(fixture.Writes.Requests);
            Assert.True(result.FoundByDuplicateCheck);
            Assert.Single(result.CreatedRecordIds);

            // The duplicate check was a fresh query (not a cached one) with the given where clause.
            var check = fixture.Quickbase.Requests.Skip(readsBefore).Single();
            Assert.Equal("{16.CT.'key-1'}", JsonNode.Parse(check.Body!)!["where"]!.GetValue<string>());
        }

        [Fact]
        public async Task A_server_error_that_created_nothing_is_retried()
        {
            fixture.Writes.Then(HttpStatusCode.BadGateway);
            fixture.Writes.Then(HttpStatusCode.OK, FakeQuickbaseWriteApi.Created(77));
            fixture.Quickbase.RespondWith = EmptyResult;

            var result = await fixture.InsertAsync(Insert());

            Assert.Equal([77], result.CreatedRecordIds);
            Assert.False(result.FoundByDuplicateCheck);
            Assert.Equal(2, fixture.Writes.Requests.Count);
        }

        [Fact]
        public async Task No_response_is_treated_like_a_server_error()
        {
            fixture.Writes.ThenNoResponse();
            fixture.Writes.Then(HttpStatusCode.OK, FakeQuickbaseWriteApi.Created(78));
            fixture.Quickbase.RespondWith = EmptyResult;

            var result = await fixture.InsertAsync(Insert());

            Assert.Equal([78], result.CreatedRecordIds);
        }

        [Fact]
        public async Task Without_a_duplicate_check_a_server_error_is_not_retried()
        {
            fixture.Writes.Then(HttpStatusCode.ServiceUnavailable);

            var ex = await Assert.ThrowsAsync<QuickbaseWriteException>(() => fixture.InsertAsync(Insert(duplicateCheck: null)));

            Assert.Equal(503, ex.StatusCode);
            Assert.Single(fixture.Writes.Requests);
        }

        [Fact]
        public async Task When_the_duplicate_check_fails_too_nothing_is_retried()
        {
            fixture.Writes.Then(HttpStatusCode.ServiceUnavailable);
            fixture.Quickbase.FailWith = HttpStatusCode.ServiceUnavailable;

            await Assert.ThrowsAsync<QuickbaseWriteException>(() => fixture.InsertAsync(Insert()));

            Assert.Single(fixture.Writes.Requests);
        }

        [Theory]
        [InlineData(HttpStatusCode.BadRequest)]
        [InlineData(HttpStatusCode.Unauthorized)]
        [InlineData(HttpStatusCode.Forbidden)]
        public async Task A_client_error_is_not_retried_and_the_token_is_not_in_the_error(HttpStatusCode status)
        {
            fixture.Writes.Then(status);

            var ex = await Assert.ThrowsAsync<QuickbaseWriteException>(() => fixture.InsertAsync(Insert()));

            Assert.Equal((int)status, ex.StatusCode);
            Assert.Single(fixture.Writes.Requests);
            Assert.DoesNotContain(QueryCacheSpecFixture.UserToken, ex.ToString());
        }

        [Fact]
        public async Task An_inactive_caller_cannot_write()
        {
            fixture.User.IsActive = false;

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => fixture.InsertAsync(Insert()));

            Assert.Empty(fixture.Writes.Requests);
            fixture.User.IsActive = true;
        }
    }

    public class The_idempotency_store(QueryCacheSpecFixture fixture) : IClassFixture<QueryCacheSpecFixture>
    {
        [Fact]
        public async Task Claims_a_new_key_once_then_returns_its_response()
        {
            var key = Guid.NewGuid().ToString();

            var first = await fixture.IdempotencyAsync(store => store.BeginAsync("deal:17511", key));
            var whileWriting = await fixture.IdempotencyAsync(store => store.BeginAsync("deal:17511", key));
            await fixture.IdempotencyAsync(async store => { await store.CompleteAsync("deal:17511", key, """{"dealRecordId":1234}"""); return 0; });
            var after = await fixture.IdempotencyAsync(store => store.BeginAsync("deal:17511", key));

            Assert.Equal(IdempotencyClaimState.Claimed, first.State);
            Assert.Equal(IdempotencyClaimState.InProgress, whileWriting.State);
            Assert.Equal(IdempotencyClaimState.Completed, after.State);
            QueryCacheSpecFixture.AssertSameJson("""{"dealRecordId":1234}""", after.ResponseJson!);
        }

        [Fact]
        public async Task The_same_key_in_another_scope_is_separate()
        {
            var key = Guid.NewGuid().ToString();

            await fixture.IdempotencyAsync(store => store.BeginAsync("deal:17511", key));
            var other = await fixture.IdempotencyAsync(store => store.BeginAsync("deal:9583", key));

            Assert.Equal(IdempotencyClaimState.Claimed, other.State);
        }

        [Fact]
        public async Task An_abandoned_claim_can_be_claimed_again()
        {
            var key = Guid.NewGuid().ToString();

            await fixture.IdempotencyAsync(store => store.BeginAsync("deal:17511", key));
            await fixture.IdempotencyAsync(async store => { await store.AbandonAsync("deal:17511", key); return 0; });
            var again = await fixture.IdempotencyAsync(store => store.BeginAsync("deal:17511", key));

            Assert.Equal(IdempotencyClaimState.Claimed, again.State);
        }

        [Fact]
        public async Task Concurrent_claims_of_one_key_let_exactly_one_through()
        {
            var key = Guid.NewGuid().ToString();

            var claims = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ =>
                fixture.IdempotencyAsync(store => store.BeginAsync("deal:17511", key))));

            Assert.Single(claims, claim => claim.State == IdempotencyClaimState.Claimed);
        }

        [Fact]
        public async Task A_claim_never_completed_can_be_taken_over_after_the_timeout_and_a_key_expires_after_retention()
        {
            var stuck = Guid.NewGuid().ToString();
            var done = Guid.NewGuid().ToString();
            await fixture.IdempotencyAsync(store => store.BeginAsync("deal:17511", stuck));
            await fixture.IdempotencyAsync(store => store.BeginAsync("deal:17511", done));
            await fixture.IdempotencyAsync(async store => { await store.CompleteAsync("deal:17511", done, "{}"); return 0; });

            fixture.Clock.Advance(TimeSpan.FromMinutes(6));
            var takenOver = await fixture.IdempotencyAsync(store => store.BeginAsync("deal:17511", stuck));
            var stillDone = await fixture.IdempotencyAsync(store => store.BeginAsync("deal:17511", done));

            fixture.Clock.Advance(TimeSpan.FromHours(24));
            var expired = await fixture.IdempotencyAsync(store => store.BeginAsync("deal:17511", done));

            Assert.Equal(IdempotencyClaimState.Claimed, takenOver.State);
            Assert.Equal(IdempotencyClaimState.Completed, stillDone.State);
            Assert.Equal(IdempotencyClaimState.Claimed, expired.State);
        }
    }
}
