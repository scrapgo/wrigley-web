using Microsoft.Extensions.Logging;

namespace ScrapGo.Core.Modules.Suppliers.Infrastructure.Quickbase;

/// <summary>
/// Suppliers from the Quickbase Suppliers table, through the shared
/// <see cref="IQuickbaseQueryService"/> (cached, resilient). Never calls
/// Quickbase directly.
/// </summary>
public sealed class QuickbaseSupplierSource(IQuickbaseQueryService quickbase, ILogger<QuickbaseSupplierSource> logger) : ISupplierSource
{
    public async Task<Sourced<SupplierDto?>> FindByRecordIdAsync(int recordId, CancellationToken cancellationToken)
    {
        var result = await QueryAsync(
            new QuickbaseQuery(SuppliersTable.TableId, SuppliersTable.DetailFields, SuppliersTable.ByRecordId(recordId)),
            cancellationToken);

        using var document = JsonDocument.Parse(result.ResponseJson);
        var supplier = Rows(document).Select(row => ToSupplier(new QuickbaseRecord(row))).FirstOrDefault();

        return new(supplier, Freshness(result));
    }

    public async Task<Sourced<SupplierDto?>> RefreshAsync(int recordId, CancellationToken cancellationToken)
    {
        // The per-supplier views are separate cache entries (one per field list): refresh
        // each so none serves the old values. One at a time: the cache shares a scoped DbContext.
        var where = SuppliersTable.ByRecordId(recordId);
        IReadOnlyList<int>[] views =
        [
            SuppliersTable.CallProspectStatusFields,
            SuppliersTable.YardCapabilitiesFields,
            SuppliersTable.TargetPricingProgressRailFields,
            SuppliersTable.OtherProspectInformationFields,
        ];
        foreach (var fields in views)
        {
            await QueryAsync(new QuickbaseQuery(SuppliersTable.TableId, fields, where), cancellationToken, forceRefresh: true);
        }

        var result = await QueryAsync(
            new QuickbaseQuery(SuppliersTable.TableId, SuppliersTable.DetailFields, where), cancellationToken, forceRefresh: true);
        using var document = JsonDocument.Parse(result.ResponseJson);
        var supplier = Rows(document).Select(row => ToSupplier(new QuickbaseRecord(row))).FirstOrDefault();

        return new(supplier, Freshness(result));
    }

    public async Task<Sourced<SupplierCallProspectStatusDto?>> FindCallProspectStatusAsync(int recordId, CancellationToken cancellationToken)
    {
        var result = await QueryAsync(
            new QuickbaseQuery(SuppliersTable.TableId, SuppliersTable.CallProspectStatusFields, SuppliersTable.ByRecordId(recordId)),
            cancellationToken);

        using var document = JsonDocument.Parse(result.ResponseJson);
        var status = Rows(document).Select(row => ToCallProspectStatus(new QuickbaseRecord(row))).FirstOrDefault();

        return new(status, Freshness(result));
    }

    public async Task<Sourced<SupplierYardCapabilitiesDto?>> FindYardCapabilitiesAsync(int recordId, CancellationToken cancellationToken)
    {
        var result = await QueryAsync(
            new QuickbaseQuery(SuppliersTable.TableId, SuppliersTable.YardCapabilitiesFields, SuppliersTable.ByRecordId(recordId)),
            cancellationToken);

        using var document = JsonDocument.Parse(result.ResponseJson);
        var capabilities = Rows(document).Select(row => ToYardCapabilities(new QuickbaseRecord(row))).FirstOrDefault();

        return new(capabilities, Freshness(result));
    }

    public async Task<Sourced<SupplierTargetPricingProgressRailDto?>> FindTargetPricingProgressRailAsync(
        int recordId, CancellationToken cancellationToken)
    {
        var result = await QueryAsync(
            new QuickbaseQuery(SuppliersTable.TableId, SuppliersTable.TargetPricingProgressRailFields, SuppliersTable.ByRecordId(recordId)),
            cancellationToken);

        using var document = JsonDocument.Parse(result.ResponseJson);
        var pricing = Rows(document).Select(row => ToTargetPricingProgressRail(new QuickbaseRecord(row))).FirstOrDefault();

        return new(pricing, Freshness(result));
    }

    public async Task<Sourced<SupplierOtherProspectInformationDto?>> FindOtherProspectInformationAsync(
        int recordId, CancellationToken cancellationToken)
    {
        var supplierResult = await QueryAsync(
            new QuickbaseQuery(SuppliersTable.TableId, SuppliersTable.OtherProspectInformationFields, SuppliersTable.ByRecordId(recordId)),
            cancellationToken);

        using var supplierDocument = JsonDocument.Parse(supplierResult.ResponseJson);
        var found = Rows(supplierDocument)
            .Select(row => new QuickbaseRecord(row))
            .Where(record => record.Int(SuppliersTable.RecordId) is not null)
            .Cast<QuickbaseRecord?>()
            .FirstOrDefault();
        if (found is not { } supplier)
        {
            // No such supplier: skip the activities query.
            return new(null, Freshness(supplierResult));
        }

        // Quickbase can't join tables, so the most recent activity is a second query.
        var activityResult = await QueryAsync(
            new QuickbaseQuery(
                CallNotesTable.TableId,
                CallNotesTable.LatestActivityFields,
                CallNotesTable.BySupplier(recordId),
                [new QuickbaseSort(CallNotesTable.DateCreated, QuickbaseSortOrder.Descending)],
                Skip: 0,
                Top: 1),
            cancellationToken);

        using var activityDocument = JsonDocument.Parse(activityResult.ResponseJson);
        var latestActivity = Rows(activityDocument)
            .Select(row => new QuickbaseRecord(row))
            .Where(record => record.Int(CallNotesTable.RecordId) is not null)
            .Select(record => new SupplierLatestActivityDto(
                record.Int(CallNotesTable.RecordId)!.Value,
                record.Int(CallNotesTable.RelatedSupplier),
                record.Text(CallNotesTable.SupplierAssignedTo),
                record.DateTime(CallNotesTable.DateCreated)))
            .FirstOrDefault();

        var information = new SupplierOtherProspectInformationDto(
            supplier.Int(SuppliersTable.RecordId)!.Value,
            supplier.Text(SuppliersTable.LeadSource),
            supplier.Text(SuppliersTable.LastReassignedSupplier),
            supplier.Text(SuppliersTable.LastModifiedBy),
            supplier.Text(SuppliersTable.RelatedSupplierOffice),
            supplier.Bool(SuppliersTable.OutOfBusiness),
            latestActivity);

        return new(information, LeastFresh(supplierResult, activityResult));
    }

    public async Task<Sourced<IReadOnlyList<SupplierInStockItemDto>?>> ListInStockItemsAsync(
        int supplierRecordId, CancellationToken cancellationToken)
    {
        var result = await QueryAsync(
            new QuickbaseQuery(InStockItemsTable.TableId, InStockItemsTable.Fields, InStockItemsTable.BySupplier(supplierRecordId)),
            cancellationToken);

        using var document = JsonDocument.Parse(result.ResponseJson);
        IReadOnlyList<SupplierInStockItemDto> items =
            [.. Rows(document).Select(row => ToInStockItem(new QuickbaseRecord(row))).OfType<SupplierInStockItemDto>()];

        return new(items, Freshness(result));
    }

    public async Task<Sourced<IReadOnlyList<SupplierContactDto>?>> ListContactsAsync(
        int supplierRecordId, CancellationToken cancellationToken)
    {
        var result = await QueryAsync(
            new QuickbaseQuery(ContactsTable.TableId, ContactsTable.Fields, ContactsTable.BySupplier(supplierRecordId)),
            cancellationToken);

        using var document = JsonDocument.Parse(result.ResponseJson);

        // The main contact first, then by last and first name (case-insensitive), then record id.
        IReadOnlyList<SupplierContactDto> contacts =
        [
            .. Rows(document)
                .Select(row => new QuickbaseRecord(row))
                .Where(record => record.Int(ContactsTable.RecordId) is not null)
                .Select(record => new SupplierContactDto(
                    record.Int(ContactsTable.RecordId)!.Value,
                    record.Int(ContactsTable.RelatedSupplier),
                    record.Text(ContactsTable.LastName),
                    record.Text(ContactsTable.FirstName),
                    record.Text(ContactsTable.Title),
                    record.Text(ContactsTable.Phone),
                    record.Text(ContactsTable.Cell),
                    record.Text(ContactsTable.Email),
                    record.Text(ContactsTable.Notes),
                    record.Bool(ContactsTable.IsMain)))
                .OrderByDescending(contact => contact.IsMain == true)
                .ThenBy(contact => contact.LastName ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                .ThenBy(contact => contact.FirstName ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                .ThenBy(contact => contact.RecordId),
        ];

        return new(contacts, Freshness(result));
    }

    public async Task<Sourced<IReadOnlyList<SupplierCallNoteDto>?>> ListCallNotesAsync(
        int supplierRecordId, CancellationToken cancellationToken)
    {
        var result = await QueryAsync(
            new QuickbaseQuery(CallNotesTable.TableId, CallNotesTable.Fields, CallNotesTable.BySupplier(supplierRecordId)),
            cancellationToken);

        using var document = JsonDocument.Parse(result.ResponseJson);

        // Newest first; notes without a date last, then by record id (newest records have the highest ids).
        IReadOnlyList<SupplierCallNoteDto> notes =
        [
            .. Rows(document)
                .Select(row => new QuickbaseRecord(row))
                .Where(record => record.Int(CallNotesTable.RecordId) is not null)
                .Select(record => new SupplierCallNoteDto(
                    record.Int(CallNotesTable.RecordId)!.Value,
                    record.DateTime(CallNotesTable.DateCreated),
                    record.Text(CallNotesTable.Notes),
                    record.Int(CallNotesTable.RelatedSupplier)))
                .OrderByDescending(note => note.DateCreated ?? DateTimeOffset.MinValue)
                .ThenByDescending(note => note.RecordId),
        ];

        return new(notes, Freshness(result));
    }

    public async Task<Sourced<IReadOnlyList<SupplierDispatchRecordDto>?>> ListDispatchRecordsAsync(
        int supplierRecordId, IReadOnlyList<string> statuses, CancellationToken cancellationToken)
    {
        var where = statuses.Count == 0
            ? DispatchRecordsTable.BySupplier(supplierRecordId)
            : DispatchRecordsTable.BySupplierWithStatus(supplierRecordId, statuses);
        var result = await QueryAsync(
            new QuickbaseQuery(DispatchRecordsTable.TableId, DispatchRecordsTable.Fields, where),
            cancellationToken);

        using var document = JsonDocument.Parse(result.ResponseJson);

        // Newest ship date first; records without one last, then by record id (newest first).
        IReadOnlyList<SupplierDispatchRecordDto> records =
        [
            .. Rows(document)
                .Select(row => ToDispatchRecord(new QuickbaseRecord(row)))
                .OfType<SupplierDispatchRecordDto>()
                .OrderByDescending(record => record.ShipDate ?? DateOnly.MinValue)
                .ThenByDescending(record => record.RecordId),
        ];

        return new(records, Freshness(result));
    }

    public async Task<Sourced<IReadOnlyList<DeliveredLoad>>> ListDeliveredLoadsAsync(
        int supplierRecordId, IReadOnlyList<string> statuses, CancellationToken cancellationToken)
    {
        var (loads, freshness) = await QueryAllAsync(
            new QuickbaseQuery(
                DispatchRecordsTable.TableId,
                DispatchRecordsTable.DashboardFields,
                DispatchRecordsTable.BySupplierWithStatus(supplierRecordId, statuses),
                [new QuickbaseSort(DispatchRecordsTable.DeliveryDate, QuickbaseSortOrder.Descending)]),
            ToDeliveredLoad,
            cancellationToken);

        return new(loads, freshness);
    }

    public async Task<Sourced<ConsumerDistanceSet>> ListConsumerDistancesAsync(
        int supplierRecordId, int radiusMiles, RadiusBasis basis, CancellationToken cancellationToken)
    {
        string? supplierAccount = null;
        var (rows, freshness) = await QueryAllAsync(
            new QuickbaseQuery(
                DistancesTable.TableId,
                DistancesTable.Fields,
                DistancesTable.WithinRadius(supplierRecordId, radiusMiles, basis),
                [new QuickbaseSort(DistancesTable.DistanceField(basis))]),
            record =>
            {
                supplierAccount ??= record.Text(DistancesTable.SupplierAccount);
                return ToConsumerDistance(record);
            },
            cancellationToken);

        return new(new ConsumerDistanceSet(supplierAccount, rows), freshness);
    }

    /// <summary>
    /// Every page of <paramref name="query"/> (<c>top</c> 1000), mapped row by row; rows
    /// mapped to null are dropped. Freshness is the least fresh page's.
    /// </summary>
    private async Task<(IReadOnlyList<T> Rows, DataFreshness Freshness)> QueryAllAsync<T>(
        QuickbaseQuery query, Func<QuickbaseRecord, T?> map, CancellationToken cancellationToken)
        where T : class
    {
        var items = new List<T>();
        QuickbaseQueryResult? leastFresh = null;
        var skip = 0;

        // Quickbase may return fewer rows than asked for, so advance by what came back.
        while (true)
        {
            var result = await QueryAsync(query with { Skip = skip, Top = DispatchRecordsTable.PageSize }, cancellationToken);
            leastFresh = leastFresh is null ? result : LeastFreshResult(leastFresh, result);

            using var document = JsonDocument.Parse(result.ResponseJson);
            var rows = Rows(document).ToList();
            items.AddRange(rows.Select(row => map(new QuickbaseRecord(row))).OfType<T>());

            var returned = Metadata(document, "numRecords") ?? rows.Count;
            skip += returned;
            if (returned == 0 || skip >= (Metadata(document, "totalRecords") ?? skip))
            {
                break;
            }
        }

        return (items, Freshness(leastFresh));
    }

    private ConsumerDistanceDto? ToConsumerDistance(QuickbaseRecord record)
    {
        if (record.Int(DistancesTable.RecordId) is not { } recordId)
        {
            return null;
        }

        var buyPrices = record.MultiText(DistancesTable.BuyPrices);
        var uoms = record.MultiText(DistancesTable.BuyUoms);
        var dates = record.MultiText(DistancesTable.EffectiveDates);
        var pos = record.MultiText(DistancesTable.PurchaseOrders);
        var prices = ConsumerDistancePrices.Parse(buyPrices, uoms, dates, pos, () => logger.LogWarning(
            "Distance record {DistanceRecordId} has price lists of different lengths (buy prices {BuyPrices}, UOMs {Uoms}, " +
            "effective dates {EffectiveDates}, POs {Pos}); only the first {Kept} are used.",
            recordId, buyPrices.Count, uoms.Count, dates.Count, pos.Count,
            Math.Min(Math.Min(buyPrices.Count, uoms.Count), Math.Min(dates.Count, pos.Count))));
        var primary = prices.Count > 0 ? prices[0] : null;

        return new ConsumerDistanceDto(
            recordId,
            record.Int(DistancesTable.RelatedConsumer),
            record.Text(DistancesTable.ConsumerAccount),
            record.Text(DistancesTable.ConsumerCity),
            record.Text(DistancesTable.ConsumerState),
            Rounded(record.Decimal(DistancesTable.HaversineMiles)),
            Rounded(record.Decimal(DistancesTable.DistanceMiles)),
            record.Text(DistancesTable.Material),
            primary?.BuyPrice,
            primary?.Uom,
            primary?.EffectiveDate,
            primary?.Po,
            prices);
    }

    private static decimal? Rounded(decimal? value) =>
        value is { } number ? Math.Round(number, 2, MidpointRounding.AwayFromZero) : null;

    public async Task<Sourced<SupplierPage>> ListAsync(
        string? search, int skip, int top, IReadOnlyCollection<int>? recordIds, CancellationToken cancellationToken)
    {
        var result = await QueryAsync(
            new QuickbaseQuery(
                SuppliersTable.TableId,
                SuppliersTable.ListFields,
                SuppliersTable.NamedLike(search, recordIds),
                [new QuickbaseSort(SuppliersTable.Account)],
                Skip: skip,
                Top: top),
            cancellationToken);

        using var document = JsonDocument.Parse(result.ResponseJson);
        // Rows without a Record ID# map to null and are dropped.
        var items = Rows(document)
            .Select(row => ToSupplier(new QuickbaseRecord(row)))
            .OfType<SupplierDto>()
            .ToList();

        var total = document.RootElement.TryGetProperty("metadata", out var metadata)
            && metadata.TryGetProperty("totalRecords", out var totalRecords)
            && totalRecords.TryGetInt32(out var count)
                ? count
                : skip + items.Count;

        return new(new SupplierPage(items, total), Freshness(result));
    }

    private async Task<QuickbaseQueryResult> QueryAsync(
        QuickbaseQuery query, CancellationToken cancellationToken, bool forceRefresh = false)
    {
        try
        {
            return await quickbase.QueryAsync(query, forceRefresh, cancellationToken);
        }
        catch (QuickbaseApiException ex)
        {
            throw new SupplierSourceUnavailableException($"Quickbase query on {query.TableId} failed (status {ex.StatusCode}).", ex);
        }
    }

    private static IEnumerable<JsonElement> Rows(JsonDocument document) =>
        document.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Array
            ? data.EnumerateArray()
            : [];

    private SupplierDto? ToSupplier(QuickbaseRecord record) =>
        record.Int(SuppliersTable.RecordId) is { } recordId
            ? new SupplierDto(
                recordId,
                record.Text(SuppliersTable.Account),
                record.Text(SuppliersTable.StreetAddress),
                record.Text(SuppliersTable.City),
                record.Text(SuppliersTable.State),
                record.Text(SuppliersTable.Country),
                record.Text(SuppliersTable.ZipCode),
                record.Text(SuppliersTable.MainContactPhone),
                record.TextList(SuppliersTable.MainContactNames),
                PaymentTermsOf(recordId, record.Text(SuppliersTable.PaymentTerms)),
                record.Text(SuppliersTable.MainEmail),
                record.User(SuppliersTable.LeadAssignedTo),
                record.Int(SuppliersTable.RelevantConsumerDistances),
                record.Text(SuppliersTable.InStockItemRecords),
                record.Int(SuppliersTable.TotalActivities),
                record.Decimal(SuppliersTable.TargetConsumerPrice),
                record.Int(SuppliersTable.DeliveredLast90Days),
                record.Int(SuppliersTable.DeliveredBefore90Days),
                QuickbaseDeadFreight.FromQuickbase(record.Bool(SuppliersTable.DeadFreight)),
                ToProfile(record),
                ToAddress(record),
                ToLead(record),
                ToMainContact(record),
                ToRelatedContact(record),
                ToActivitySummary(record),
                ToDealSummary(record),
                ToDistanceSummary(record),
                ToShippingSummary(record),
                ToSettlement(record),
                ToTargetPricing(record),
                ToCallProspectStatus(record)!,
                ToYardCapabilities(record)!,
                ToTargetPricingProgressRail(record)!)
            : null;

    private static SupplierProfileDto ToProfile(QuickbaseRecord record) => new(
        record.Text(SuppliersTable.CompanyType),
        record.Text(SuppliersTable.AlternativeName),
        record.Text(SuppliersTable.Phone),
        record.Text(SuppliersTable.CompanyPhone),
        record.Text(SuppliersTable.AlternatePhone),
        record.Text(SuppliersTable.LocalPhone),
        record.Text(SuppliersTable.Website),
        record.Text(SuppliersTable.Street2),
        record.Choice(SuppliersTable.ProvinceOfCanada),
        record.Choice(SuppliersTable.SalesRegion),
        record.Decimal(SuppliersTable.Latitude),
        record.Decimal(SuppliersTable.Longitude),
        record.Text(SuppliersTable.DotNumber),
        record.Text(SuppliersTable.FederalTaxId),
        record.Bool(SuppliersTable.Headquarters),
        record.Int(SuppliersTable.RelatedSupplierParent),
        record.Text(SuppliersTable.SupplierParentName),
        record.Bool(SuppliersTable.CurrentCustomer),
        record.Choice(SuppliersTable.HouseAccount),
        record.Bool(SuppliersTable.GoodSupplier),
        record.Bool(SuppliersTable.AccountNameMisspelled),
        record.Bool(SuppliersTable.OutOfBusiness),
        record.Bool(SuppliersTable.RemoveFromAllReports),
        record.Text(SuppliersTable.RelatedSupplierOffice),
        record.Bool(SuppliersTable.RentsMobileCrusher),
        record.Bool(SuppliersTable.NeedsMobileCrusher),
        record.Bool(SuppliersTable.ShredderProvidesMobileCrushing),
        record.Text(SuppliersTable.BubbleId),
        record.Int(SuppliersTable.CietradeId),
        record.Int(SuppliersTable.OldRecordId),
        record.Text(SuppliersTable.Keyword),
        record.Text(SuppliersTable.LkqCompanyNumberFormula),
        record.Text(SuppliersTable.LkqCompanyNo),
        record.Text(SuppliersTable.LkqPlantManagerEmail),
        record.YesNo(SuppliersTable.IsPyp),
        record.Text(SuppliersTable.PypNamingConvention),
        record.DateTime(SuppliersTable.DateCreated),
        record.DateTime(SuppliersTable.DateModified),
        record.User(SuppliersTable.RecordOwner),
        record.User(SuppliersTable.LastModifiedByUser));

    private static SupplierAddressDto ToAddress(QuickbaseRecord record) => new(
        record.Text(SuppliersTable.AddressStreet1),
        record.Text(SuppliersTable.AddressStreet2),
        record.Text(SuppliersTable.AddressCity),
        record.Choice(SuppliersTable.AddressRegion),
        record.Text(SuppliersTable.AddressPostalCode),
        record.Text(SuppliersTable.AddressCountry));

    private static SupplierLeadDto ToLead(QuickbaseRecord record) => new(
        record.Text(SuppliersTable.LeadSource),
        record.Choice(SuppliersTable.Stage),
        record.Text(SuppliersTable.StageFormula),
        record.User(SuppliersTable.LeadOwner),
        record.DateTime(SuppliersTable.DateAssigned),
        record.Text(SuppliersTable.LeadDescription),
        record.Choice(SuppliersTable.LatestLeadStatus),
        record.Bool(SuppliersTable.OkToAssign),
        record.Choice(SuppliersTable.Action),
        record.Choice(SuppliersTable.InfoQuality),
        record.Choice(SuppliersTable.CallStatus),
        record.Date(SuppliersTable.CallDate),
        record.Date(SuppliersTable.FollowUpDate),
        record.Date(SuppliersTable.DayOfWeekToBeCalled),
        record.Bool(SuppliersTable.CallBackTomorrow),
        record.Text(SuppliersTable.LastCallStage),
        record.Int(SuppliersTable.RelatedSupplierStatus),
        record.Text(SuppliersTable.SupplierStatus),
        record.Text(SuppliersTable.SupplierStatusDescription),
        record.DateTime(SuppliersTable.LastReassignedSupplier),
        record.Date(SuppliersTable.LastDateReassigned),
        record.Date(SuppliersTable.FirstDateContacted),
        record.TextList(SuppliersTable.ListOfAssigned),
        record.TextList(SuppliersTable.ListOfAssignedAms));

    private static SupplierMainContactDto ToMainContact(QuickbaseRecord record) => new(
        record.TextList(SuppliersTable.MainContactFirstNames),
        record.TextList(SuppliersTable.MainContactLastNames),
        record.TextList(SuppliersTable.MainContactEmails),
        record.TextList(SuppliersTable.MainContactPhones),
        record.YesNo(SuppliersTable.MainContactMissing),
        record.Int(SuppliersTable.NumberOfMainContacts),
        record.Int(SuppliersTable.MainContactsMissingEmail),
        record.Int(SuppliersTable.NumberOfContacts),
        record.Int(SuppliersTable.ContactsWithEmail));

    private static SupplierRelatedContactDto ToRelatedContact(QuickbaseRecord record) => new(
        record.Int(SuppliersTable.RelatedContact),
        record.Text(SuppliersTable.RelatedContactFullName),
        record.Text(SuppliersTable.RelatedContactFirstName),
        record.Text(SuppliersTable.RelatedContactLastName),
        record.Text(SuppliersTable.RelatedContactEmail),
        record.Text(SuppliersTable.RelatedContactPhone),
        record.Text(SuppliersTable.RelatedContactType),
        record.Int(SuppliersTable.RelatedContactMinimumRecordId));

    private static SupplierActivitySummaryDto ToActivitySummary(QuickbaseRecord record) => new(
        record.Int(SuppliersTable.ActivityRecords),
        record.Int(SuppliersTable.ActivitiesCurrentAm),
        record.Int(SuppliersTable.ActivitiesWithDecisionMaker),
        record.Int(SuppliersTable.ActivitiesWithNoContact),
        record.Int(SuppliersTable.CallOrEmailActivities),
        record.Int(SuppliersTable.CallActivities),
        record.Int(SuppliersTable.EmailActivities),
        record.Int(SuppliersTable.CallActivitiesWithEmptyNotes),
        record.Int(SuppliersTable.CallActivitiesWithNotes),
        record.Int(SuppliersTable.ViableActivities),
        record.Int(SuppliersTable.ActivitiesAssignedToOtherAm),
        record.Int(SuppliersTable.DealActivitiesWithoutDecisionMaker),
        record.DateTime(SuppliersTable.DateOfMostRecentCall),
        record.Date(SuppliersTable.MostRecentCallDate),
        record.TextList(SuppliersTable.MostRecentCallNote),
        record.Date(SuppliersTable.LastDayOfWeekOfCall),
        record.DateTime(SuppliersTable.MaximumActivityDateCreated),
        record.Date(SuppliersTable.MaximumActivityDateModified),
        record.TextList(SuppliersTable.LatestSupplierStage),
        record.TextList(SuppliersTable.LatestDealActivityStatus),
        record.Text(SuppliersTable.LatestDealStatus));

    private static SupplierDealSummaryDto ToDealSummary(QuickbaseRecord record) => new(
        record.Int(SuppliersTable.NumberOfDeals),
        record.Int(SuppliersTable.NumberOfQuotes),
        record.Int(SuppliersTable.LatestDealRecordId),
        record.DateTime(SuppliersTable.MaximumDealDateModified),
        record.Int(SuppliersTable.DealsAssignedToOther),
        record.TextList(SuppliersTable.DealAssignees));

    private static SupplierDistanceSummaryDto ToDistanceSummary(QuickbaseRecord record) => new(
        record.Int(SuppliersTable.ConsumersWithin500Miles),
        record.Int(SuppliersTable.ConsumerMilesUnder500),
        record.Decimal(SuppliersTable.TotalDistanceMiles),
        record.Decimal(SuppliersTable.TotalDistanceMilesUnder500),
        record.Int(SuppliersTable.ZeroDistances),
        record.Int(SuppliersTable.SameStateZeroDistances),
        record.Int(SuppliersTable.RelevantConsumerDistanceRecords),
        record.Int(SuppliersTable.DistanceRecords),
        record.Int(SuppliersTable.MissingDistances));

    private static SupplierShippingSummaryDto ToShippingSummary(QuickbaseRecord record) => new(
        record.Date(SuppliersTable.FirstDeliveryDate),
        record.Int(SuppliersTable.DispatchRecords),
        record.Int(SuppliersTable.DispatchRecordsWithCityMismatch),
        record.TextList(SuppliersTable.ShipperCities),
        record.Int(SuppliersTable.DailySspRecords),
        record.YesNo(SuppliersTable.CanCreatePurchaseOrder),
        record.Int(SuppliersTable.InStockItemCount),
        record.Int(SuppliersTable.InStockItemsWithTruckType),
        record.TextList(SuppliersTable.InStockMaterialTypes));

    private static SupplierSettlementDto ToSettlement(QuickbaseRecord record) => new(
        record.Choice(SuppliersTable.Terms),
        record.Date(SuppliersTable.SettlementStartDate),
        record.Date(SuppliersTable.SettlementEndDate),
        record.Date(SuppliersTable.SettlementPaymentDate),
        record.Decimal(SuppliersTable.MinimumWeightLbs),
        record.Decimal(SuppliersTable.TotalSettlementAmount),
        record.Decimal(SuppliersTable.TotalSettlementAmountByPaymentDate),
        record.Int(SuppliersTable.ChargebackExpensesEffective),
        record.Int(SuppliersTable.ChargebackExpensesPayment),
        record.Int(SuppliersTable.DeadFreightExpensesEffective),
        record.Int(SuppliersTable.DeadFreightExpensesPayment),
        record.Int(SuppliersTable.AdjustmentExpensesEffective),
        record.Int(SuppliersTable.AdjustmentExpensesPayment),
        record.Int(SuppliersTable.AdvanceExpensesEffective),
        record.Int(SuppliersTable.AdvanceExpensesPayment));

    private static SupplierTargetPricingDto ToTargetPricing(QuickbaseRecord record) => new(
        record.Int(SuppliersTable.RelatedTargetPrice),
        record.Text(SuppliersTable.TargetPriceConsumerAccount),
        record.Int(SuppliersTable.TargetRelatedMaterial),
        record.Decimal(SuppliersTable.TargetCostOfFreight),
        record.Decimal(SuppliersTable.TargetOfferMargin));

    private static SupplierTargetPricingProgressRailDto? ToTargetPricingProgressRail(QuickbaseRecord record) =>
        record.Int(SuppliersTable.RecordId) is { } recordId
            ? new SupplierTargetPricingProgressRailDto(
                recordId,
                record.Text(SuppliersTable.TargetMaterial),
                record.Decimal(SuppliersTable.TargetBreakEven),
                record.Decimal(SuppliersTable.TargetOffer),
                record.Text(SuppliersTable.TargetUom),
                record.Decimal(SuppliersTable.TrucksPerWeek),
                record.Decimal(SuppliersTable.TargetFreightPerUom),
                record.Decimal(SuppliersTable.TargetFreightCost),
                record.Decimal(SuppliersTable.TargetConsumerPrice),
                record.Decimal(SuppliersTable.PriceInNetTons),
                record.Decimal(SuppliersTable.PriceInLbs),
                record.Decimal(SuppliersTable.PriceInCwt),
                record.Decimal(SuppliersTable.PriceInGrossTons),
                record.Text(SuppliersTable.TargetPoNumber),
                record.Decimal(SuppliersTable.PriceChangeFromPrior),
                record.Text(SuppliersTable.Account),
                record.Int(SuppliersTable.RelatedTargetPrice),
                record.Text(SuppliersTable.TargetPriceConsumerAccount),
                record.Decimal(SuppliersTable.TargetCostOfFreight),
                record.Decimal(SuppliersTable.TargetOfferMargin))
            : null;

    private static SupplierYardCapabilitiesDto? ToYardCapabilities(QuickbaseRecord record) =>
        record.Int(SuppliersTable.RecordId) is { } recordId
            ? new SupplierYardCapabilitiesDto(
                recordId,
                record.Bool(SuppliersTable.CrusherOnSite),
                record.Bool(SuppliersTable.LoggerOnSite),
                record.Bool(SuppliersTable.LoadFlatbeds),
                record.Bool(SuppliersTable.LoadDumps),
                record.Bool(SuppliersTable.MobileCrusher),
                record.Bool(SuppliersTable.CanExport),
                record.Bool(SuppliersTable.HasGaylordBoxes),
                record.Bool(SuppliersTable.BalerOnSite),
                record.Bool(SuppliersTable.HasScale),
                record.Bool(SuppliersTable.LoadVanTrailers),
                record.Bool(SuppliersTable.HasLoadWrap),
                record.Bool(SuppliersTable.UsesOwnTrucks),
                record.Bool(SuppliersTable.RailAccess))
            : null;

    private SupplierCallProspectStatusDto? ToCallProspectStatus(QuickbaseRecord record) =>
        record.Int(SuppliersTable.RecordId) is { } recordId
            ? new SupplierCallProspectStatusDto(
                recordId,
                record.Text(SuppliersTable.ContactWithDecisionMakerMade),
                record.Text(SuppliersTable.ProspectStatus),
                ChoiceOf(recordId, "last call result", LastCallResults.Catalog, record.Choice(SuppliersTable.LastCallResult)),
                ChoiceOf(recordId, "supplier objection", SupplierObjections.Catalog, record.Choice(SuppliersTable.SupplierObjections)),
                record.DateTime(SuppliersTable.CallBackDate),
                record.Text(SuppliersTable.ObjectionExplained),
                record.Text(SuppliersTable.CallNotes))
            : null;

    private SupplierInStockItemDto? ToInStockItem(QuickbaseRecord record)
    {
        if (record.Int(InStockItemsTable.RecordId) is not { } recordId)
        {
            return null;
        }

        var packaging = ChoiceOf(recordId, "packaging", InStockItemDropdowns.Preparations, record.Choice(InStockItemsTable.Packaging));
        return new SupplierInStockItemDto(
            recordId,
            record.Int(InStockItemsTable.RelatedSupplier),
            ChoiceOf(recordId, "material type", InStockItemDropdowns.MaterialTypes, record.Choice(InStockItemsTable.MaterialType)),
            packaging,
            packaging,
            record.Decimal(InStockItemsTable.Weight),
            ChoiceOf(recordId, "unit of measure", InStockItemDropdowns.UnitsOfMeasure, record.Choice(InStockItemsTable.UnitOfMeasure)),
            record.Decimal(InStockItemsTable.TargetOffer),
            ChoiceOf(recordId, "truck type", InStockItemDropdowns.TruckTypes, record.Choice(InStockItemsTable.TruckType)),
            record.Decimal(InStockItemsTable.TrucksPerWeek),
            record.Decimal(InStockItemsTable.Volume));
    }

    private SupplierDispatchRecordDto? ToDispatchRecord(QuickbaseRecord record)
    {
        if (record.Int(DispatchRecordsTable.RecordId) is not { } recordId)
        {
            return null;
        }

        var city = record.Text(DispatchRecordsTable.ConsumerCity);
        var state = record.Text(DispatchRecordsTable.ConsumerState);
        return new SupplierDispatchRecordDto(
            recordId,
            record.Text(DispatchRecordsTable.LoadNumber),
            DispatchRecordsTable.FormatConsumer(record.Text(DispatchRecordsTable.Consumer), city, state),
            city,
            state,
            record.Text(DispatchRecordsTable.CarrierDriver),
            record.Text(DispatchRecordsTable.Material),
            record.Decimal(DispatchRecordsTable.Weight),
            record.Date(DispatchRecordsTable.ShipDate),
            record.Date(DispatchRecordsTable.DeliveryDate),
            ChoiceOf(recordId, "dispatch status", DispatchStatuses.Catalog, record.Choice(DispatchRecordsTable.Status)),
            record.Text(DispatchRecordsTable.Supplier),
            record.Text(DispatchRecordsTable.GoToSupplier),
            record.Text(DispatchRecordsTable.ScaleTicketNumber),
            record.Text(DispatchRecordsTable.ShipperPoNumbers),
            record.Text(DispatchRecordsTable.PickUpTime),
            record.Text(DispatchRecordsTable.OriginationCity),
            record.Text(DispatchRecordsTable.OriginationState),
            record.Choice(DispatchRecordsTable.EquipmentType),
            record.Decimal(DispatchRecordsTable.CarrierFee),
            record.Decimal(DispatchRecordsTable.TotalGrossWt),
            record.Decimal(DispatchRecordsTable.TotalTareWt),
            record.Decimal(DispatchRecordsTable.TotalNetWt),
            record.Decimal(DispatchRecordsTable.SalePrice),
            record.Decimal(DispatchRecordsTable.BuyPrice),
            record.Decimal(DispatchRecordsTable.PaymentAmount),
            record.Date(DispatchRecordsTable.PaymentDate),
            record.Decimal(DispatchRecordsTable.GrossProfit),
            record.Decimal(DispatchRecordsTable.TotalCommissions),
            record.Decimal(DispatchRecordsTable.TotalFreightCommissionExpense),
            record.Decimal(DispatchRecordsTable.DeadFreight),
            record.Date(DispatchRecordsTable.PayDateOverride),
            record.Decimal(DispatchRecordsTable.WeightInGt),
            record.Bool(DispatchRecordsTable.DeadFreightRequirements),
            record.Decimal(DispatchRecordsTable.TotalDeadFreightViaCietrade),
            record.Choice(DispatchRecordsTable.DeadFreightChargeExceptions),
            record.Bool(DispatchRecordsTable.SupplierIsDeadFreightExempt),
            record.Decimal(DispatchRecordsTable.MinimumWeight),
            record.Decimal(DispatchRecordsTable.TotalGrossSalesRevenue));
    }

    /// <summary>A dropdown field as its enum; unknown text is returned as null and logged.</summary>
    private TEnum? ChoiceOf<TEnum>(int recordId, string fieldName, DropdownCatalog<TEnum> catalog, string? text)
        where TEnum : struct, Enum
    {
        if (QuickbaseDropdowns.TryFromQuickbase(catalog, text, out var value))
        {
            return value;
        }

        if (!string.IsNullOrWhiteSpace(text))
        {
            logger.LogWarning("Supplier {RecordId} has {Field} {Value} that isn't a known value; returned as empty.", recordId, fieldName, text);
        }

        return null;
    }

    /// <summary>
    /// Field 320 as <see cref="PaymentTerms"/>. Text that isn't a known value is
    /// returned as null and logged, so the dropdown shows "not set" rather than
    /// a value Quickbase doesn't hold.
    /// </summary>
    private PaymentTerms? PaymentTermsOf(int recordId, string? text)
    {
        if (QuickbasePaymentTerms.TryFromQuickbase(text, out var terms))
        {
            return terms;
        }

        if (!string.IsNullOrWhiteSpace(text))
        {
            logger.LogWarning("Supplier {RecordId} has payment terms {PaymentTerms} that aren't a known value; returned as empty.", recordId, text);
        }

        return null;
    }

    private static DataFreshness Freshness(QuickbaseQueryResult result) => new(result.Source.ToString(), result.FetchedAt);

    /// <summary>
    /// Freshness of a response built from two queries: the earlier fetch, and the
    /// worse source (StaleCache, then Cache, then Quickbase).
    /// </summary>
    private static DataFreshness LeastFresh(QuickbaseQueryResult first, QuickbaseQueryResult second) =>
        Freshness(LeastFreshResult(first, second));

    private static QuickbaseQueryResult LeastFreshResult(QuickbaseQueryResult first, QuickbaseQueryResult second)
    {
        static int Staleness(QuickbaseResultSource source) => source switch
        {
            QuickbaseResultSource.StaleCache => 2,
            QuickbaseResultSource.Cache => 1,
            _ => 0,
        };

        var source = Staleness(first.Source) >= Staleness(second.Source) ? first.Source : second.Source;
        var fetchedAt = first.FetchedAt <= second.FetchedAt ? first.FetchedAt : second.FetchedAt;
        return first with { Source = source, FetchedAt = fetchedAt };
    }

    /// <summary>An integer from the response's <c>metadata</c> (e.g. <c>numRecords</c>, <c>totalRecords</c>).</summary>
    private static int? Metadata(JsonDocument document, string name) =>
        document.RootElement.TryGetProperty("metadata", out var metadata)
        && metadata.TryGetProperty(name, out var value)
        && value.TryGetInt32(out var number)
            ? number
            : null;

    private static DeliveredLoad? ToDeliveredLoad(QuickbaseRecord record) =>
        record.Int(DispatchRecordsTable.RecordId) is { } recordId
            ? new DeliveredLoad(
                recordId,
                record.Text(DispatchRecordsTable.LoadNumber),
                record.Text(DispatchRecordsTable.ShipperPoNumbers),
                record.Date(DispatchRecordsTable.DeliveryDate),
                record.Decimal(DispatchRecordsTable.PaymentAmount),
                record.Date(DispatchRecordsTable.PaymentDate),
                record.Decimal(DispatchRecordsTable.BuyPrice),
                record.Choice(DispatchRecordsTable.Status),
                record.Decimal(DispatchRecordsTable.PaymentAmountQuote))
            : null;
}
