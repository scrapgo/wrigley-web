namespace ScrapGo.Core.Modules.Suppliers.Infrastructure.Quickbase;

/// <summary>The Quickbase Suppliers table (<c>bqrcgnatz</c>) and the field ids this module reads.</summary>
/// <remarks>Field ids match the legacy integration's <c>SupplierFieldMap</c> (liverpool) where they overlap.</remarks>
public static class SuppliersTable
{
    public const string TableId = "bqrcgnatz";

    /// <summary>Quickbase's built-in Record ID#: the only unique key (names repeat).</summary>
    public const int RecordId = 3;
    public const int Account = 8;
    public const int StreetAddress = 9;
    public const int City = 10;
    public const int State = 11;
    public const int ZipCode = 12;
    public const int RelevantConsumerDistances = 28;
    public const int Country = 64;
    public const int LeadAssignedTo = 74;
    public const int TotalActivities = 116;
    public const int MainContactNames = 123;
    public const int DeliveredLast90Days = 129;
    public const int InStockItemRecords = 133;
    public const int DeliveredBefore90Days = 214;
    public const int CallBackDate = 181;
    public const int ProspectStatus = 192;
    public const int LastCallResult = 193;
    public const int ContactWithDecisionMakerMade = 197;
    public const int SupplierObjections = 236;
    public const int ObjectionExplained = 238;

    /// <summary>Call Notes. (The legacy integration's field map uses 136, which is wrong.)</summary>
    public const int CallNotes = 97;

    // Yard capabilities (checkboxes).
    public const int CrusherOnSite = 65;
    public const int LoadFlatbeds = 78;
    public const int LoadDumps = 182;
    public const int LoadVanTrailers = 183;
    public const int UsesOwnTrucks = 184;
    public const int BalerOnSite = 185;
    public const int LoggerOnSite = 186;
    public const int HasLoadWrap = 187;
    public const int CanExport = 204;
    public const int HasGaylordBoxes = 205;
    public const int MobileCrusher = 225;
    public const int RailAccess = 230;
    public const int HasScale = 359;

    // Target Pricing — Progress Rail.
    public const int TargetOffer = 336;
    public const int TargetUom = 337;
    public const int TrucksPerWeek = 339;
    public const int TargetFreightPerUom = 340;
    public const int TargetFreightCost = 341;
    public const int TargetBreakEven = 342;
    public const int PriceInNetTons = 345;
    public const int PriceInLbs = 347;
    public const int PriceInCwt = 348;
    public const int PriceInGrossTons = 349;
    public const int TargetMaterial = 352;
    public const int TargetPoNumber = 358;
    public const int PriceChangeFromPrior = 363;

    // Other Prospect Information (Documents & Other), all text except Out of Business.
    public const int LeadSource = 77;
    public const int LastReassignedSupplier = 152;
    public const int RelatedSupplierOffice = 157;
    public const int LastModifiedBy = 175;

    /// <summary>Out of Business? (checkbox).</summary>
    public const int OutOfBusiness = 215;

    public const int MainEmail = 301;
    public const int PaymentTerms = 320;

    /// <summary>
    /// Dead Freight (checkbox): checked is Not Exempt, unchecked Exempt. The
    /// legacy integration calls it <c>DeadFreightExempt</c>, but checked does not mean exempt.
    /// </summary>
    public const int DeadFreight = 321;
    public const int TargetConsumerPrice = 346;
    public const int MainContactPhone = 355;

    // Profile: company, identifiers and record housekeeping.
    public const int DateCreated = 1;
    public const int DateModified = 2;
    public const int RecordOwner = 4;

    /// <summary>Last Modified By (user). Field 175 is the same as text.</summary>
    public const int LastModifiedByUser = 5;
    public const int Phone = 15;
    public const int Latitude = 18;
    public const int Longitude = 19;
    public const int HouseAccount = 33;
    public const int CompanyPhone = 62;
    public const int CompanyType = 63;
    public const int CurrentCustomer = 66;
    public const int DotNumber = 70;
    public const int FederalTaxId = 71;
    public const int OldRecordId = 80;
    public const int SalesRegion = 83;
    public const int Street2 = 86;
    public const int Website = 87;
    public const int GoodSupplier = 128;
    public const int RemoveFromAllReports = 148;
    public const int BubbleId = 164;
    public const int CietradeId = 169;
    public const int AlternatePhone = 172;
    public const int AlternativeName = 173;
    public const int AccountNameMisspelled = 206;
    public const int Keyword = 218;
    public const int RelatedSupplierParent = 222;
    public const int SupplierParentName = 223;
    public const int Headquarters = 224;
    public const int ProvinceOfCanada = 292;
    public const int RentsMobileCrusher = 302;
    public const int NeedsMobileCrusher = 303;
    public const int ShredderProvidesMobileCrushing = 304;
    public const int LkqCompanyNumberFormula = 323;
    public const int LkqPlantManagerEmail = 324;
    public const int IsPyp = 325;
    public const int PypNamingConvention = 326;
    public const int LkqCompanyNo = 327;
    public const int LocalPhone = 328;

    // "New QB Address Field" (294), a composite; its parts are read one by one.
    public const int AddressStreet1 = 295;
    public const int AddressStreet2 = 296;
    public const int AddressCity = 297;
    public const int AddressRegion = 298;
    public const int AddressPostalCode = 299;
    public const int AddressCountry = 300;

    // Lead and call workflow.
    public const int CallDate = 61;
    public const int DateAssigned = 67;
    public const int LatestLeadStatus = 73;
    public const int LeadDescription = 75;
    public const int LeadOwner = 76;
    public const int OkToAssign = 79;
    public const int Stage = 84;
    public const int RelatedSupplierStatus = 137;
    public const int SupplierStatus = 138;
    public const int SupplierStatusDescription = 139;
    public const int CallStatus = 140;
    public const int FollowUpDate = 141;
    public const int ListOfAssignedAms = 145;
    public const int InfoQuality = 179;
    public const int Action = 180;

    /// <summary>Stage (Formula): the stage Quickbase works out (Shipping, dormant, Viable, Out, ...).</summary>
    public const int StageFormula = 191;
    public const int DayOfWeekToBeCalled = 272;
    public const int LastCallStage = 285;
    public const int CallBackTomorrow = 286;
    public const int LastDateReassigned = 314;
    public const int FirstDateContacted = 316;
    public const int ListOfAssigned = 317;

    // Main contact (summaries of the Contacts table, Main? = 1) and the Related Contact lookups.
    public const int RelatedContact = 82;
    public const int NumberOfContacts = 95;
    public const int MainContactEmails = 122;
    public const int ContactsWithEmail = 126;
    public const int RelatedContactFullName = 135;
    public const int RelatedContactFirstName = 165;
    public const int RelatedContactLastName = 166;
    public const int RelatedContactEmail = 167;
    public const int RelatedContactPhone = 176;
    public const int RelatedContactType = 178;
    public const int RelatedContactMinimumRecordId = 209;
    public const int MainContactPhones = 354;
    public const int MainContactFirstNames = 360;

    /// <summary>Main Contact Missing: a "Yes"/"No" formula (no main contact first name).</summary>
    public const int MainContactMissing = 393;
    public const int MainContactLastNames = 398;
    public const int MainContactsMissingEmail = 403;
    public const int NumberOfMainContacts = 410;

    // Activity summaries (Call Notes / Activities table).
    public const int ActivitiesCurrentAm = 99;
    public const int LatestDealActivityStatus = 109;
    public const int LatestDealStatus = 110;
    public const int ActivitiesWithDecisionMaker = 115;
    public const int DealActivitiesWithoutDecisionMaker = 117;
    public const int ActivitiesWithNoContact = 132;
    public const int ActivitiesAssignedToOtherAm = 146;
    public const int CallOrEmailActivities = 151;
    public const int LatestSupplierStage = 195;
    public const int MaximumActivityDateModified = 201;
    public const int CallActivitiesWithEmptyNotes = 210;
    public const int CallActivitiesWithNotes = 211;
    public const int DateOfMostRecentCall = 212;
    public const int MostRecentCallNote = 213;
    public const int CallActivities = 235;
    public const int EmailActivities = 254;
    public const int MostRecentCallDate = 273;
    public const int LastDayOfWeekOfCall = 274;
    public const int ViableActivities = 282;
    public const int MaximumActivityDateCreated = 283;
    public const int ActivityRecords = 284;

    // Deal and quote summaries.
    public const int NumberOfQuotes = 29;
    public const int NumberOfDeals = 91;
    public const int LatestDealRecordId = 105;
    public const int MaximumDealDateModified = 107;
    public const int DealsAssignedToOther = 113;
    public const int DealAssignees = 114;

    // Consumer distance summaries (Distances table).
    public const int ConsumersWithin500Miles = 101;
    public const int TotalDistanceMiles = 118;
    public const int TotalDistanceMilesUnder500 = 143;
    public const int ConsumerMilesUnder500 = 144;
    public const int SameStateZeroDistances = 256;
    public const int ZeroDistances = 257;
    public const int MissingDistances = 258;
    public const int RelevantConsumerDistanceRecords = 309;
    public const int DistanceRecords = 310;

    // Shipping: ITS Dispatch, SSPs and in-stock items.
    public const int InStockItemCount = 188;
    public const int DispatchRecordsWithCityMismatch = 227;
    public const int ShipperCities = 228;
    public const int DispatchRecords = 231;
    public const int InStockItemsWithTruckType = 232;
    public const int FirstDeliveryDate = 313;
    public const int DailySspRecords = 362;

    /// <summary>Create Daily ssp Filter: a "Yes"/"No" formula, Yes when a purchase order may be requested.</summary>
    public const int CanCreatePurchaseOrder = 388;
    public const int InStockMaterialTypes = 402;

    // Settlement statement (Cietrade expenses).
    public const int Terms = 277;
    public const int ChargebackExpensesEffective = 368;
    public const int DeadFreightExpensesEffective = 369;
    public const int AdjustmentExpensesEffective = 370;
    public const int TotalSettlementAmount = 372;
    public const int AdvanceExpensesEffective = 373;
    public const int SettlementStartDate = 374;
    public const int SettlementEndDate = 375;
    public const int MinimumWeightLbs = 377;
    public const int SettlementPaymentDate = 379;
    public const int TotalSettlementAmountByPaymentDate = 380;
    public const int ChargebackExpensesPayment = 383;
    public const int DeadFreightExpensesPayment = 384;
    public const int AdjustmentExpensesPayment = 385;
    public const int AdvanceExpensesPayment = 386;

    // Target pricing source (Consumer Price Sheet).
    public const int RelatedTargetPrice = 343;
    public const int TargetPriceConsumerAccount = 344;
    public const int TargetCostOfFreight = 351;
    public const int TargetOfferMargin = 353;
    public const int TargetRelatedMaterial = 357;

    /// <summary>The detail fields the portal's original query asked for, in that order.</summary>
    private static readonly IReadOnlyList<int> CoreFields =
    [
        RecordId, Account, StreetAddress, City, State, Country, ZipCode, MainContactPhone, MainContactNames,
        PaymentTerms, MainEmail, LeadAssignedTo, RelevantConsumerDistances, InStockItemRecords, TotalActivities,
        TargetConsumerPrice, DeliveredLast90Days, DeliveredBefore90Days, DeadFreight,
    ];

    public static readonly IReadOnlyList<int> ProfileFields =
    [
        CompanyType, AlternativeName, Phone, CompanyPhone, AlternatePhone, LocalPhone, Website, Street2,
        ProvinceOfCanada, SalesRegion, Latitude, Longitude, DotNumber, FederalTaxId, Headquarters,
        RelatedSupplierParent, SupplierParentName, CurrentCustomer, HouseAccount, GoodSupplier, AccountNameMisspelled,
        OutOfBusiness, RemoveFromAllReports, RelatedSupplierOffice, RentsMobileCrusher, NeedsMobileCrusher,
        ShredderProvidesMobileCrushing, BubbleId, CietradeId, OldRecordId, Keyword, LkqCompanyNumberFormula,
        LkqCompanyNo, LkqPlantManagerEmail, IsPyp, PypNamingConvention, DateCreated, DateModified, RecordOwner,
        LastModifiedByUser,
    ];

    public static readonly IReadOnlyList<int> AddressFields =
    [
        AddressStreet1, AddressStreet2, AddressCity, AddressRegion, AddressPostalCode, AddressCountry,
    ];

    public static readonly IReadOnlyList<int> LeadFields =
    [
        LeadSource, Stage, StageFormula, LeadOwner, DateAssigned, LeadDescription, LatestLeadStatus, OkToAssign,
        Action, InfoQuality, CallStatus, CallDate, FollowUpDate, DayOfWeekToBeCalled, CallBackTomorrow, LastCallStage,
        RelatedSupplierStatus, SupplierStatus, SupplierStatusDescription, LastReassignedSupplier, LastDateReassigned,
        FirstDateContacted, ListOfAssigned, ListOfAssignedAms,
    ];

    public static readonly IReadOnlyList<int> MainContactFields =
    [
        MainContactFirstNames, MainContactLastNames, MainContactEmails, MainContactPhones, MainContactMissing,
        NumberOfMainContacts, MainContactsMissingEmail, NumberOfContacts, ContactsWithEmail,
    ];

    public static readonly IReadOnlyList<int> RelatedContactFields =
    [
        RelatedContact, RelatedContactFullName, RelatedContactFirstName, RelatedContactLastName, RelatedContactEmail,
        RelatedContactPhone, RelatedContactType, RelatedContactMinimumRecordId,
    ];

    public static readonly IReadOnlyList<int> ActivityFields =
    [
        ActivityRecords, ActivitiesCurrentAm, ActivitiesWithDecisionMaker, ActivitiesWithNoContact,
        CallOrEmailActivities, CallActivities, EmailActivities, CallActivitiesWithEmptyNotes, CallActivitiesWithNotes,
        ViableActivities, ActivitiesAssignedToOtherAm, DealActivitiesWithoutDecisionMaker, DateOfMostRecentCall,
        MostRecentCallDate, MostRecentCallNote, LastDayOfWeekOfCall, MaximumActivityDateCreated,
        MaximumActivityDateModified, LatestSupplierStage, LatestDealActivityStatus, LatestDealStatus,
    ];

    public static readonly IReadOnlyList<int> DealFields =
    [
        NumberOfDeals, NumberOfQuotes, LatestDealRecordId, MaximumDealDateModified, DealsAssignedToOther, DealAssignees,
    ];

    public static readonly IReadOnlyList<int> DistanceFields =
    [
        ConsumersWithin500Miles, ConsumerMilesUnder500, TotalDistanceMiles, TotalDistanceMilesUnder500, ZeroDistances,
        SameStateZeroDistances, RelevantConsumerDistanceRecords, DistanceRecords, MissingDistances,
    ];

    public static readonly IReadOnlyList<int> ShippingFields =
    [
        FirstDeliveryDate, DispatchRecords, DispatchRecordsWithCityMismatch, ShipperCities, DailySspRecords,
        CanCreatePurchaseOrder, InStockItemCount, InStockItemsWithTruckType, InStockMaterialTypes,
    ];

    public static readonly IReadOnlyList<int> SettlementFields =
    [
        Terms, SettlementStartDate, SettlementEndDate, SettlementPaymentDate, MinimumWeightLbs, TotalSettlementAmount,
        TotalSettlementAmountByPaymentDate, ChargebackExpensesEffective, ChargebackExpensesPayment,
        DeadFreightExpensesEffective, DeadFreightExpensesPayment, AdjustmentExpensesEffective, AdjustmentExpensesPayment,
        AdvanceExpensesEffective, AdvanceExpensesPayment,
    ];

    public static readonly IReadOnlyList<int> TargetPricingFields =
    [
        RelatedTargetPrice, TargetPriceConsumerAccount, TargetRelatedMaterial, TargetCostOfFreight, TargetOfferMargin,
    ];

    /// <summary>The call and prospect status view's fields.</summary>
    public static readonly IReadOnlyList<int> CallProspectStatusFields =
    [
        RecordId, ContactWithDecisionMakerMade, ProspectStatus, LastCallResult, SupplierObjections, CallBackDate,
        ObjectionExplained, CallNotes,
    ];

    /// <summary>The yard capabilities view's fields, in the order the portal's query asks for them.</summary>
    public static readonly IReadOnlyList<int> YardCapabilitiesFields =
    [
        RecordId, CrusherOnSite, LoggerOnSite, LoadFlatbeds, LoadDumps, MobileCrusher, CanExport, HasGaylordBoxes,
        BalerOnSite, HasScale, LoadVanTrailers, HasLoadWrap, UsesOwnTrucks, RailAccess,
    ];

    /// <summary>The Target Pricing — Progress Rail view's fields, in the order the portal's query asks for them.</summary>
    public static readonly IReadOnlyList<int> TargetPricingProgressRailFields =
    [
        RecordId, TargetMaterial, TargetBreakEven, TargetOffer, TargetUom, TrucksPerWeek, TargetFreightPerUom,
        TargetFreightCost, TargetConsumerPrice, PriceInNetTons, PriceInLbs, PriceInCwt, PriceInGrossTons,
        TargetPoNumber, PriceChangeFromPrior,

        // For the Calculate Supplier Pricing modal: its header (supplier, consumer) and results.
        Account, RelatedTargetPrice, TargetPriceConsumerAccount, TargetCostOfFreight, TargetOfferMargin,
    ];

    /// <summary>The Other Prospect Information view's fields, in the order the portal's query asks for them.</summary>
    public static readonly IReadOnlyList<int> OtherProspectInformationFields =
    [
        RecordId, LeadSource, LastReassignedSupplier, LastModifiedBy, RelatedSupplierOffice, OutOfBusiness,
    ];

    /// <summary>
    /// The stored fields the portal may write (create and update). Everything else (formulas,
    /// lookups, summaries, built-ins, append-only Lead Description, the Call Notes report
    /// link) is refused before a row reaches Quickbase. Record ID# (3) is the merge key on
    /// updates only.
    /// </summary>
    public static readonly IReadOnlySet<int> Writable = new HashSet<int>
    {
        Account, StreetAddress, City, State, ZipCode, Country, LeadAssignedTo, PaymentTerms, DeadFreight,

        // Profile
        CompanyType, AlternativeName, Phone, CompanyPhone, AlternatePhone, LocalPhone, Website, Street2,
        ProvinceOfCanada, SalesRegion, Latitude, Longitude, DotNumber, FederalTaxId, Headquarters,
        RelatedSupplierParent, CurrentCustomer, HouseAccount, GoodSupplier, AccountNameMisspelled, OutOfBusiness,
        RemoveFromAllReports, RelatedSupplierOffice, RentsMobileCrusher, NeedsMobileCrusher,
        ShredderProvidesMobileCrushing, BubbleId, CietradeId, OldRecordId, Keyword, LkqCompanyNo, LkqPlantManagerEmail,

        // Address parts
        AddressStreet1, AddressStreet2, AddressCity, AddressRegion, AddressPostalCode, AddressCountry,

        // Lead
        LeadSource, Stage, LeadOwner, DateAssigned, LatestLeadStatus, OkToAssign, Action, InfoQuality, CallStatus,
        CallDate, FollowUpDate, DayOfWeekToBeCalled, CallBackTomorrow, LastCallStage, RelatedSupplierStatus,

        RelatedContact,

        // Settlement
        Terms, SettlementStartDate, SettlementEndDate, SettlementPaymentDate, MinimumWeightLbs,

        RelatedTargetPrice,

        // Call status
        LastCallResult, SupplierObjections, CallBackDate,

        // Yard capabilities
        CrusherOnSite, LoggerOnSite, LoadFlatbeds, LoadDumps, MobileCrusher, CanExport, HasGaylordBoxes,
        BalerOnSite, HasScale, LoadVanTrailers, HasLoadWrap, UsesOwnTrucks, RailAccess,

        // Target Pricing — Progress Rail
        TargetOffer, TargetUom, TrucksPerWeek, TargetFreightPerUom, TargetFreightCost,
    };

    /// <summary>
    /// The detail view's fields: the original query's fields in their order, then every
    /// group's (each field once). Left out on purpose: report links (dblink), button and
    /// URL formulas (some embed app tokens), HTML and email-template formulas, file
    /// attachments, and Quickbase housekeeping (duplicate-check GetRecords formulas,
    /// Today/Now/User formulas, text-slicing helpers, automation trigger checkboxes,
    /// Max ID tracker lookups, "Unnamed" fields).
    /// </summary>
    public static readonly IReadOnlyList<int> DetailFields =
    [
        .. new[]
        {
            CoreFields, ProfileFields, AddressFields, LeadFields, MainContactFields, RelatedContactFields,
            ActivityFields, DealFields, DistanceFields, ShippingFields, SettlementFields, TargetPricingFields,
            CallProspectStatusFields, YardCapabilitiesFields, TargetPricingProgressRailFields,
        }.SelectMany(fields => fields).Distinct(),
    ];

    /// <summary>The list's safe summary fields; internal detail fields are fetched only by record ID.</summary>
    public static readonly IReadOnlyList<int> ListFields = [RecordId, Account, City, State, TotalActivities];

    /// <summary>
    /// <c>{3.EX.'17511'}</c>: exactly this record.
    /// </summary>
    public static string ByRecordId(int recordId) => $"{{{RecordId}.EX.'{recordId}'}}";

    /// <summary>
    /// Suppliers with a name (<c>{8.XEX.''}</c>), optionally also containing
    /// <paramref name="search"/> (<c>{8.CT.'...'}</c>), and optionally only
    /// the given Record IDs (<c>({3.EX.'1'}OR{3.EX.'2'})</c>, ascending, so equal
    /// scopes share a cache entry).
    /// </summary>
    public static string NamedLike(string? search, IReadOnlyCollection<int>? recordIds = null)
    {
        var where = search is null
            ? $"{{{Account}.XEX.''}}"
            : $"{{{Account}.XEX.''}}AND{{{Account}.CT.'{EscapeValue(search)}'}}";

        return recordIds is null ? where : $"({string.Join("OR", recordIds.Order().Select(ByRecordId))})AND{where}";
    }

    /// <summary>Quickbase query values are single-quoted; a backslash escapes a quote or another backslash.</summary>
    public static string EscapeValue(string value) => value.Replace("\\", "\\\\").Replace("'", "\\'");
}
