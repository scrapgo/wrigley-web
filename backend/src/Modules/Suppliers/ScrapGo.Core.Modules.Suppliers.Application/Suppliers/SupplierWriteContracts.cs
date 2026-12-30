namespace ScrapGo.Core.Modules.Suppliers.Application.Suppliers;

/// <summary>
/// The body of <c>POST /api/suppliers</c> (create) and <c>PUT /api/suppliers/{recordId}</c>
/// (update): the Suppliers table fields this API may write, shaped like <see cref="SupplierDto"/>,
/// so a client can send back what it read. Fields Quickbase works out (formulas, lookups,
/// summaries) and anything else not listed are ignored if sent. The Record ID# comes from
/// the route, never from the body.
/// </summary>
/// <remarks>
/// <para>
/// Update rules: the top-level fields are always replaced. A group (<see cref="Profile"/>,
/// <see cref="Address"/>, …) left out or sent as null leaves its fields unchanged; a group
/// that is sent replaces every field it lists, and a null field clears it (a checkbox
/// becomes unchecked). Create writes only the values given.
/// </para>
/// <para>Dropdowns are the exact Quickbase text (matched without regard to case).</para>
/// </remarks>
/// <param name="Account">Field 8, the supplier's name. Required.</param>
/// <param name="StreetAddress">Field 9.</param>
/// <param name="City">Field 10.</param>
/// <param name="State">Field 11: a two-letter code (Oregon is spelled out in Quickbase; "OR" is accepted).</param>
/// <param name="Country">Field 64: "United States" or "Canada".</param>
/// <param name="ZipCode">Field 12.</param>
/// <param name="PaymentTerms">Field 320.</param>
/// <param name="LeadAssignedTo">Field 74: a Quickbase user, by <c>id</c> (as read).</param>
/// <param name="DeadFreight">Field 321 (checkbox): <c>Not Exempt</c> is checked; null unchecks it (Exempt).</param>
public sealed record SaveSupplierRequest(
    string? Account,
    string? StreetAddress,
    string? City,
    string? State,
    string? Country,
    string? ZipCode,
    PaymentTerms? PaymentTerms,
    SupplierUserDto? LeadAssignedTo,
    DeadFreight? DeadFreight,
    SupplierProfileInput? Profile = null,
    SupplierAddressInput? Address = null,
    SupplierLeadInput? Lead = null,
    SupplierRelatedContactInput? RelatedContact = null,
    SupplierSettlementInput? Settlement = null,
    SupplierTargetPricingInput? TargetPricing = null,
    SupplierCallProspectStatusInput? CallProspectStatus = null,
    SupplierYardCapabilitiesInput? YardCapabilities = null,
    SupplierTargetPricingProgressRailInput? TargetPricingProgressRail = null);

/// <summary>The writable profile fields (see <see cref="SupplierProfileDto"/> for field ids).</summary>
/// <param name="ProvinceOfCanada">Field 292 (open dropdown).</param>
/// <param name="SalesRegion">Field 83 (open dropdown).</param>
/// <param name="Latitude">Field 18, -90 to 90.</param>
/// <param name="Longitude">Field 19, -180 to 180.</param>
/// <param name="RelatedSupplierParent">Field 222: a Supplier Parent's Record ID#.</param>
/// <param name="HouseAccount">Field 33: "Yes" or "No".</param>
/// <param name="RelatedSupplierOffice">Field 157 (numeric): a whole number, as text (the way it's read).</param>
/// <param name="BubbleId">Field 164: unique across suppliers.</param>
/// <param name="LkqPlantManagerEmail">Field 324: an email address.</param>
public sealed record SupplierProfileInput(
    string? CompanyType,
    string? AlternativeName,
    string? Phone,
    string? CompanyPhone,
    string? AlternatePhone,
    string? LocalPhone,
    string? Website,
    string? Street2,
    string? ProvinceOfCanada,
    string? SalesRegion,
    decimal? Latitude,
    decimal? Longitude,
    string? DotNumber,
    string? FederalTaxId,
    bool? Headquarters,
    int? RelatedSupplierParent,
    bool? CurrentCustomer,
    string? HouseAccount,
    bool? GoodSupplier,
    bool? AccountNameMisspelled,
    bool? OutOfBusiness,
    bool? RemovedFromAllReports,
    string? RelatedSupplierOffice,
    bool? RentsMobileCrusher,
    bool? NeedsMobileCrusher,
    bool? ShredderProvidesMobileCrushing,
    string? BubbleId,
    int? CietradeId,
    int? OldRecordId,
    string? Keyword,
    string? LkqCompanyNo,
    string? LkqPlantManagerEmail);

/// <summary>The "New QB Address Field" (294) parts.</summary>
/// <param name="Region">Field 298: a two-letter code.</param>
public sealed record SupplierAddressInput(
    string? Street1, string? Street2, string? City, string? Region, string? PostalCode, string? Country);

/// <summary>The writable lead fields (see <see cref="SupplierLeadDto"/>). Lead Description (75) is append-only, so it isn't here.</summary>
/// <param name="Stage">Field 84 (open dropdown).</param>
/// <param name="LeadOwner">Field 76: a Quickbase user, by <c>id</c>.</param>
/// <param name="LatestLeadStatus">Field 73: Warm, Cold or Hot.</param>
/// <param name="Action">Field 180 (open dropdown).</param>
/// <param name="InfoQuality">Field 179 (open dropdown).</param>
/// <param name="CallStatus">Field 140: Hot, Warm, Cold, Not a good deal or Bad Info.</param>
/// <param name="RelatedSupplierStatus">Field 137: a Supplier Status option's Record ID#.</param>
public sealed record SupplierLeadInput(
    string? LeadSource,
    string? Stage,
    SupplierUserDto? LeadOwner,
    DateTimeOffset? DateAssigned,
    string? LatestLeadStatus,
    bool? OkToAssign,
    string? Action,
    string? InfoQuality,
    string? CallStatus,
    DateOnly? CallDate,
    DateOnly? FollowUpDate,
    DateOnly? DayOfWeekToBeCalled,
    bool? CallBackTomorrow,
    string? LastCallStage,
    int? RelatedSupplierStatus);

/// <param name="RecordId">Field 82: a Contacts record's Record ID#. Its lookups (135, 165, …) follow.</param>
public sealed record SupplierRelatedContactInput(int? RecordId);

/// <param name="Terms">Field 277: "Net 5" or "Net 10".</param>
/// <param name="StartDate">Field 374; on or before <paramref name="EndDate"/>.</param>
/// <param name="EndDate">Field 375.</param>
/// <param name="PaymentDate">Field 379.</param>
/// <param name="MinimumWeightLbs">Field 377, 0 or more.</param>
public sealed record SupplierSettlementInput(
    string? Terms, DateOnly? StartDate, DateOnly? EndDate, DateOnly? PaymentDate, decimal? MinimumWeightLbs);

/// <param name="RelatedTargetPrice">
/// Field 343: the Consumer Price Sheet row. Target Material (352), the prices in each unit
/// (345, 347–349), Target PO Number (358) and Price Change (363) are its lookups.
/// </param>
public sealed record SupplierTargetPricingInput(int? RelatedTargetPrice);

/// <summary>
/// The writable call status fields. Prospect Status (192), Contact with Decision Maker (197) and
/// Objection Explained (238) are formulas, and Call Notes are kept in the Call Notes table.
/// </summary>
/// <param name="LastCallResult">Field 193.</param>
/// <param name="SupplierObjection">Field 236.</param>
/// <param name="CallBackDate">Field 181.</param>
public sealed record SupplierCallProspectStatusInput(
    LastCallResult? LastCallResult, SupplierObjection? SupplierObjection, DateTimeOffset? CallBackDate);

/// <summary>The yard capabilities (all checkboxes; see <see cref="SupplierYardCapabilitiesDto"/> for field ids). Null unchecks.</summary>
public sealed record SupplierYardCapabilitiesInput(
    bool? CrusherOnSite,
    bool? LoggerOnSite,
    bool? LoadFlatbeds,
    bool? LoadDumps,
    bool? MobileCrusher,
    bool? CanExport,
    bool? HasGaylordBoxes,
    bool? BalerOnSite,
    bool? HasScale,
    bool? LoadVanTrailers,
    bool? HasLoadWrap,
    bool? UsesOwnTrucks,
    bool? RailAccess);

/// <summary>
/// The writable Target Pricing — Progress Rail fields: the body of
/// <c>PUT /api/suppliers/{recordId}/target-pricing-progress-rail</c>, and the
/// <c>targetPricingProgressRail</c> group of <see cref="SaveSupplierRequest"/>.
/// </summary>
/// <remarks>
/// The rest of <see cref="SupplierTargetPricingProgressRailDto"/> is worked out by Quickbase
/// and ignored if sent: Target Break Even (342) and Target Consumer Price (346) are formulas;
/// Target Material, the prices per unit, Target PO Number and Price Change from Prior are
/// lookups of the Related Target Price (343, <see cref="SupplierTargetPricingInput"/>).
/// Every field is replaced; null clears it.
/// </remarks>
/// <param name="TargetOffer">Field 336 (currency), 0 or more.</param>
/// <param name="TargetUom">Field 337: NT, lbs, GT or CWT.</param>
/// <param name="TrucksPerWeek">Field 339, 0 or more.</param>
/// <param name="TargetFreightPerUom">Field 340, more than 0 (Target Cost of Freight divides by it).</param>
/// <param name="TargetFreightCost">Field 341 (currency), 0 or more.</param>
public sealed record SupplierTargetPricingProgressRailInput(
    decimal? TargetOffer,
    string? TargetUom,
    decimal? TrucksPerWeek,
    decimal? TargetFreightPerUom,
    decimal? TargetFreightCost);

/// <summary>A create or update that Quickbase accepted.</summary>
/// <param name="RecordId">The supplier's Record ID#.</param>
/// <param name="Supplier">The supplier as Quickbase now holds it; null when it couldn't be re-read (the write still stands).</param>
/// <param name="Freshness">Of the re-read; null with <paramref name="Supplier"/>.</param>
public sealed record SupplierSavedResponse(int RecordId, SupplierDto? Supplier, DataFreshness? Freshness);

/// <summary>A Target Pricing — Progress Rail update that Quickbase accepted.</summary>
/// <param name="TargetPricingProgressRail">As Quickbase now holds it, formulas and lookups included; null when it couldn't be re-read.</param>
public sealed record SupplierTargetPricingProgressRailSavedResponse(
    int RecordId, SupplierTargetPricingProgressRailDto? TargetPricingProgressRail, DataFreshness? Freshness);
