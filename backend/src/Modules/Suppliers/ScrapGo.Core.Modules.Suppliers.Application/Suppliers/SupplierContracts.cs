namespace ScrapGo.Core.Modules.Suppliers.Application.Suppliers;

/// <summary>A Quickbase user, e.g. who a lead is assigned to.</summary>
public sealed record SupplierUserDto(string? Id, string? Email, string? Name);

/// <summary>
/// One supplier's details from the Quickbase Suppliers table. Null means empty in Quickbase.
/// The top-level fields are the portal's original ones; the rest of the table is grouped.
/// </summary>
/// <param name="PaymentTerms">Quickbase field 320, one of <see cref="Suppliers.PaymentTerms"/>; null when empty or not a known value.</param>
/// <param name="DeadFreight">Quickbase field 321 (checkbox): checked is <see cref="Suppliers.DeadFreight.NotExempt"/>, unchecked <see cref="Suppliers.DeadFreight.Exempt"/>; null only if Quickbase sent no value.</param>
/// <param name="Profile">Company, identifiers and record housekeeping.</param>
/// <param name="Address">The "New QB Address Field" (294), part by part.</param>
/// <param name="Lead">Lead and call workflow.</param>
/// <param name="MainContact">Summaries of the supplier's contacts.</param>
/// <param name="RelatedContact">The Related Contact (82) and its lookups.</param>
/// <param name="Activity">Summaries of the supplier's activities (Call Notes).</param>
/// <param name="Deals">Summaries of the supplier's deals and quotes.</param>
/// <param name="Distances">Summaries of the supplier's consumer distances.</param>
/// <param name="Shipping">ITS Dispatch, SSP and in-stock item summaries.</param>
/// <param name="Settlement">Settlement statement inputs and totals.</param>
/// <param name="TargetPricing">The target price the Progress Rail pricing is based on.</param>
/// <param name="CallProspectStatus">The same as <c>…/call-prospect-status</c>.</param>
/// <param name="YardCapabilities">The same as <c>…/yard-capabilities</c>.</param>
/// <param name="TargetPricingProgressRail">The same as <c>…/target-pricing-progress-rail</c>.</param>
public sealed record SupplierDto(
    int RecordId,
    string? Account,
    string? StreetAddress,
    string? City,
    string? State,
    string? Country,
    string? ZipCode,
    string? MainContactPhone,
    IReadOnlyList<string> MainContactNames,
    PaymentTerms? PaymentTerms,
    string? MainEmail,
    SupplierUserDto? LeadAssignedTo,
    int? RelevantConsumerDistances,
    string? InStockItemRecords,
    int? TotalActivities,
    decimal? TargetConsumerPrice,
    int? DeliveredLast90Days,
    int? DeliveredBefore90Days,
    DeadFreight? DeadFreight,
    SupplierProfileDto Profile,
    SupplierAddressDto Address,
    SupplierLeadDto Lead,
    SupplierMainContactDto MainContact,
    SupplierRelatedContactDto RelatedContact,
    SupplierActivitySummaryDto Activity,
    SupplierDealSummaryDto Deals,
    SupplierDistanceSummaryDto Distances,
    SupplierShippingSummaryDto Shipping,
    SupplierSettlementDto Settlement,
    SupplierTargetPricingDto TargetPricing,
    SupplierCallProspectStatusDto CallProspectStatus,
    SupplierYardCapabilitiesDto YardCapabilities,
    SupplierTargetPricingProgressRailDto TargetPricingProgressRail);

/// <summary>A supplier's company details, identifiers and record housekeeping. Null means empty in Quickbase.</summary>
/// <param name="CompanyType">Field 63 (text).</param>
/// <param name="AlternativeName">Field 173 (text).</param>
/// <param name="Phone">Field 15 (phone).</param>
/// <param name="CompanyPhone">Field 62, "Company - Phone" (text).</param>
/// <param name="AlternatePhone">Field 172 (phone).</param>
/// <param name="LocalPhone">Field 328 (phone).</param>
/// <param name="Website">Field 87 (text).</param>
/// <param name="Street2">Field 86 (text).</param>
/// <param name="ProvinceOfCanada">Field 292 (dropdown, exact text).</param>
/// <param name="SalesRegion">Field 83 (dropdown, exact text; Quickbase's choices include stray phone numbers).</param>
/// <param name="Latitude">Field 18 (numeric).</param>
/// <param name="Longitude">Field 19 (numeric).</param>
/// <param name="DotNumber">Field 70, "DOT #" (text).</param>
/// <param name="FederalTaxId">Field 71, "Federal Tax ID #" (text).</param>
/// <param name="Headquarters">Field 224, "Headquarters?" (checkbox).</param>
/// <param name="RelatedSupplierParent">Field 222: the Supplier Parent's Record ID#.</param>
/// <param name="SupplierParentName">Field 223, "Supplier Parent - Name" (lookup).</param>
/// <param name="CurrentCustomer">Field 66 (checkbox).</param>
/// <param name="HouseAccount">Field 33 (dropdown, "Yes" or "No").</param>
/// <param name="GoodSupplier">Field 128, "Good Supplier (Others are duplicates)" (checkbox).</param>
/// <param name="AccountNameMisspelled">Field 206 (checkbox).</param>
/// <param name="OutOfBusiness">Field 215, "Out of Business CB" (checkbox).</param>
/// <param name="RemovedFromAllReports">Field 148, "Remove from all Reports CB" (checkbox).</param>
/// <param name="RelatedSupplierOffice">Field 157, "Related Supplier (office)" (numeric, as text).</param>
/// <param name="RentsMobileCrusher">Field 302 (checkbox).</param>
/// <param name="NeedsMobileCrusher">Field 303 (checkbox).</param>
/// <param name="ShredderProvidesMobileCrushing">Field 304 (checkbox).</param>
/// <param name="BubbleId">Field 164 (text, unique).</param>
/// <param name="CietradeId">Field 169 (numeric).</param>
/// <param name="OldRecordId">Field 80 (numeric).</param>
/// <param name="Keyword">Field 218 (text).</param>
/// <param name="LkqCompanyNumberFormula">Field 323, "LKQ Co # (formula)": the account's last 4 characters for LKQ/PYP yards.</param>
/// <param name="LkqCompanyNo">Field 327 (text).</param>
/// <param name="LkqPlantManagerEmail">Field 324 (email).</param>
/// <param name="IsPyp">Field 325, "PYP?" (a "Yes"/"No" formula, as a bool).</param>
/// <param name="PypNamingConvention">Field 326 (formula text).</param>
/// <param name="DateCreated">Field 1, Quickbase's built-in Date Created (UTC).</param>
/// <param name="DateModified">Field 2, Quickbase's built-in Date Modified (UTC).</param>
/// <param name="RecordOwner">Field 4 (user).</param>
/// <param name="LastModifiedBy">Field 5 (user).</param>
public sealed record SupplierProfileDto(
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
    string? SupplierParentName,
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
    string? LkqCompanyNumberFormula,
    string? LkqCompanyNo,
    string? LkqPlantManagerEmail,
    bool? IsPyp,
    string? PypNamingConvention,
    DateTimeOffset? DateCreated,
    DateTimeOffset? DateModified,
    SupplierUserDto? RecordOwner,
    SupplierUserDto? LastModifiedBy);

/// <summary>The supplier's "New QB Address Field" (294). Null means empty in Quickbase.</summary>
/// <param name="Street1">Field 295.</param>
/// <param name="Street2">Field 296.</param>
/// <param name="City">Field 297.</param>
/// <param name="Region">Field 298, "State/Region" (dropdown, exact text).</param>
/// <param name="PostalCode">Field 299.</param>
/// <param name="Country">Field 300 (defaults to "United States" in Quickbase).</param>
public sealed record SupplierAddressDto(
    string? Street1, string? Street2, string? City, string? Region, string? PostalCode, string? Country);

/// <summary>A supplier's lead and call workflow fields. Dropdowns are exact Quickbase text; null means empty.</summary>
/// <param name="LeadSource">Field 77 (text).</param>
/// <param name="Stage">Field 84 (dropdown, e.g. "New Lead").</param>
/// <param name="StageFormula">Field 191, "Stage (Formula)": Shipping, dormant, Scrap Hauls, New Prospect, Viable, Sam, Consumer, Delete, Out or undefined.</param>
/// <param name="LeadOwner">Field 76 (user).</param>
/// <param name="DateAssigned">Field 67 (date/time).</param>
/// <param name="LeadDescription">Field 75 (append-only multi-line text).</param>
/// <param name="LatestLeadStatus">Field 73 (dropdown: Hot, Warm, Cold).</param>
/// <param name="OkToAssign">Field 79 (checkbox).</param>
/// <param name="Action">Field 180 (dropdown).</param>
/// <param name="InfoQuality">Field 179 (dropdown).</param>
/// <param name="CallStatus">Field 140 (dropdown).</param>
/// <param name="CallDate">Field 61 (date).</param>
/// <param name="FollowUpDate">Field 141 (date).</param>
/// <param name="DayOfWeekToBeCalled">Field 272 (date).</param>
/// <param name="CallBackTomorrow">Field 286 (checkbox).</param>
/// <param name="LastCallStage">Field 285 (text).</param>
/// <param name="RelatedSupplierStatus">Field 137: the Supplier Status option's Record ID#.</param>
/// <param name="SupplierStatus">Field 138, "Supplier Status - Status" (lookup).</param>
/// <param name="SupplierStatusDescription">Field 139 (lookup).</param>
/// <param name="LastDateAccountReassigned">Field 152 (summary date/time of the latest Reassignment activity).</param>
/// <param name="LastDateReassigned">Field 314 (summary date).</param>
/// <param name="FirstDateContacted">Field 316 (summary date).</param>
/// <param name="ListOfAssigned">Field 317 (combined text of the activities' assignees).</param>
/// <param name="ListOfAssignedAms">Field 145, "List of Assigned to AM's" (combined text).</param>
public sealed record SupplierLeadDto(
    string? LeadSource,
    string? Stage,
    string? StageFormula,
    SupplierUserDto? LeadOwner,
    DateTimeOffset? DateAssigned,
    string? LeadDescription,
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
    int? RelatedSupplierStatus,
    string? SupplierStatus,
    string? SupplierStatusDescription,
    DateTimeOffset? LastDateAccountReassigned,
    DateOnly? LastDateReassigned,
    DateOnly? FirstDateContacted,
    IReadOnlyList<string> ListOfAssigned,
    IReadOnlyList<string> ListOfAssignedAms);

/// <summary>Summaries of the supplier's contacts (Contacts table, main contact is Main? checked).</summary>
/// <param name="FirstNames">Field 360 (combined text of the main contacts).</param>
/// <param name="LastNames">Field 398 (combined text).</param>
/// <param name="Emails">Field 122 (combined text).</param>
/// <param name="Phones">Field 354 (combined text).</param>
/// <param name="MainContactMissing">Field 393 (a "Yes"/"No" formula, as a bool).</param>
/// <param name="NumberOfMainContacts">Field 410.</param>
/// <param name="MainContactsMissingEmail">Field 403.</param>
/// <param name="NumberOfContacts">Field 95.</param>
/// <param name="ContactsWithEmail">Field 126.</param>
public sealed record SupplierMainContactDto(
    IReadOnlyList<string> FirstNames,
    IReadOnlyList<string> LastNames,
    IReadOnlyList<string> Emails,
    IReadOnlyList<string> Phones,
    bool? MainContactMissing,
    int? NumberOfMainContacts,
    int? MainContactsMissingEmail,
    int? NumberOfContacts,
    int? ContactsWithEmail);

/// <summary>The supplier's Related Contact (field 82) and its lookups. Null means empty in Quickbase.</summary>
/// <param name="RecordId">Field 82: the contact's Record ID#.</param>
/// <param name="FullName">Field 135.</param>
/// <param name="FirstName">Field 165.</param>
/// <param name="LastName">Field 166.</param>
/// <param name="Email">Field 167.</param>
/// <param name="Phone">Field 176.</param>
/// <param name="ContactType">Field 178.</param>
/// <param name="MinimumRecordId">Field 209, "Contact - Minimum Record ID#".</param>
public sealed record SupplierRelatedContactDto(
    int? RecordId,
    string? FullName,
    string? FirstName,
    string? LastName,
    string? Email,
    string? Phone,
    string? ContactType,
    int? MinimumRecordId);

/// <summary>Summaries of the supplier's activities (Call Notes table). Counts are 0 when there are none.</summary>
/// <param name="ActivityRecords">Field 284.</param>
/// <param name="ActivitiesCurrentAm">Field 99, calls and emails by the current AM.</param>
/// <param name="ActivitiesWithDecisionMaker">Field 115.</param>
/// <param name="ActivitiesWithNoContact">Field 132.</param>
/// <param name="CallOrEmailActivities">Field 151 (with notes).</param>
/// <param name="CallActivities">Field 235.</param>
/// <param name="EmailActivities">Field 254.</param>
/// <param name="CallActivitiesWithEmptyNotes">Field 210.</param>
/// <param name="CallActivitiesWithNotes">Field 211.</param>
/// <param name="ViableActivities">Field 282.</param>
/// <param name="ActivitiesAssignedToOtherAm">Field 146, where the current assignee didn't enter the note.</param>
/// <param name="DealActivitiesWithoutDecisionMaker">Field 117.</param>
/// <param name="DateOfMostRecentCall">Field 212, "Date of Most Recent Call (with Notes)" (date/time).</param>
/// <param name="MostRecentCallDate">Field 273 (date).</param>
/// <param name="MostRecentCallNote">Field 213 (combined text).</param>
/// <param name="LastDayOfWeekOfCall">Field 274 (date).</param>
/// <param name="MaximumDateCreated">Field 283, the newest non-reassignment activity (date/time).</param>
/// <param name="MaximumDateModified">Field 201 (date).</param>
/// <param name="LatestSupplierStage">Field 195 (combined text).</param>
/// <param name="LatestDealActivityStatus">Field 109 (combined text).</param>
/// <param name="LatestDealStatus">Field 110 (formula text, "No Activities for this Deal Yet" without any).</param>
public sealed record SupplierActivitySummaryDto(
    int? ActivityRecords,
    int? ActivitiesCurrentAm,
    int? ActivitiesWithDecisionMaker,
    int? ActivitiesWithNoContact,
    int? CallOrEmailActivities,
    int? CallActivities,
    int? EmailActivities,
    int? CallActivitiesWithEmptyNotes,
    int? CallActivitiesWithNotes,
    int? ViableActivities,
    int? ActivitiesAssignedToOtherAm,
    int? DealActivitiesWithoutDecisionMaker,
    DateTimeOffset? DateOfMostRecentCall,
    DateOnly? MostRecentCallDate,
    IReadOnlyList<string> MostRecentCallNote,
    DateOnly? LastDayOfWeekOfCall,
    DateTimeOffset? MaximumDateCreated,
    DateOnly? MaximumDateModified,
    IReadOnlyList<string> LatestSupplierStage,
    IReadOnlyList<string> LatestDealActivityStatus,
    string? LatestDealStatus);

/// <summary>Summaries of the supplier's deals and quotes.</summary>
/// <param name="NumberOfDeals">Field 91.</param>
/// <param name="NumberOfQuotes">Field 29.</param>
/// <param name="LatestDealRecordId">Field 105.</param>
/// <param name="MaximumDateModified">Field 107 (date/time).</param>
/// <param name="DealsAssignedToOther">Field 113, deals whose assignee isn't the supplier's.</param>
/// <param name="DealAssignees">Field 114 (combined text).</param>
public sealed record SupplierDealSummaryDto(
    int? NumberOfDeals,
    int? NumberOfQuotes,
    int? LatestDealRecordId,
    DateTimeOffset? MaximumDateModified,
    int? DealsAssignedToOther,
    IReadOnlyList<string> DealAssignees);

/// <summary>Summaries of the supplier's consumer distances (Distances table).</summary>
/// <param name="ConsumersWithin500Miles">Field 101 (non-zero distances).</param>
/// <param name="ConsumerMilesUnder500">Field 144.</param>
/// <param name="TotalDistanceMiles">Field 118.</param>
/// <param name="TotalDistanceMilesUnder500">Field 143.</param>
/// <param name="ZeroDistances">Field 257.</param>
/// <param name="SameStateZeroDistances">Field 256.</param>
/// <param name="RelevantConsumerDistanceRecords">Field 309.</param>
/// <param name="DistanceRecords">Field 310.</param>
/// <param name="MissingDistances">Field 258 (formula: 94 less the relevant non-zero distances).</param>
public sealed record SupplierDistanceSummaryDto(
    int? ConsumersWithin500Miles,
    int? ConsumerMilesUnder500,
    decimal? TotalDistanceMiles,
    decimal? TotalDistanceMilesUnder500,
    int? ZeroDistances,
    int? SameStateZeroDistances,
    int? RelevantConsumerDistanceRecords,
    int? DistanceRecords,
    int? MissingDistances);

/// <summary>ITS Dispatch, SSP and in-stock item summaries.</summary>
/// <param name="FirstDeliveryDate">Field 313 (date).</param>
/// <param name="DispatchRecords">Field 231.</param>
/// <param name="DispatchRecordsWithCityMismatch">Field 227.</param>
/// <param name="ShipperCities">Field 228 (combined text).</param>
/// <param name="DailySspRecords">Field 362.</param>
/// <param name="CanCreatePurchaseOrder">
/// Field 388, "Create Daily ssp Filter" (a "Yes"/"No" formula, as a bool): Viable, dormant or
/// Shipping, with payment terms and a main contact's name, phone and email.
/// </param>
/// <param name="InStockItemCount">Field 188.</param>
/// <param name="InStockItemsWithTruckType">Field 232.</param>
/// <param name="InStockMaterialTypes">Field 402 (combined text).</param>
public sealed record SupplierShippingSummaryDto(
    DateOnly? FirstDeliveryDate,
    int? DispatchRecords,
    int? DispatchRecordsWithCityMismatch,
    IReadOnlyList<string> ShipperCities,
    int? DailySspRecords,
    bool? CanCreatePurchaseOrder,
    int? InStockItemCount,
    int? InStockItemsWithTruckType,
    IReadOnlyList<string> InStockMaterialTypes);

/// <summary>Settlement statement inputs and totals (Cietrade expenses). Null means empty in Quickbase.</summary>
/// <param name="Terms">Field 277 (dropdown, exact text; the legacy terms field, see field 320 for payment terms).</param>
/// <param name="StartDate">Field 374 (date).</param>
/// <param name="EndDate">Field 375 (date).</param>
/// <param name="PaymentDate">Field 379 (date).</param>
/// <param name="MinimumWeightLbs">Field 377 (numeric).</param>
/// <param name="TotalAmount">Field 372 (currency), by effective dates.</param>
/// <param name="TotalAmountByPaymentDate">Field 380 (currency).</param>
/// <param name="ChargebackExpensesEffective">Field 368.</param>
/// <param name="ChargebackExpensesPayment">Field 383.</param>
/// <param name="DeadFreightExpensesEffective">Field 369.</param>
/// <param name="DeadFreightExpensesPayment">Field 384.</param>
/// <param name="AdjustmentExpensesEffective">Field 370.</param>
/// <param name="AdjustmentExpensesPayment">Field 385.</param>
/// <param name="AdvanceExpensesEffective">Field 373.</param>
/// <param name="AdvanceExpensesPayment">Field 386.</param>
public sealed record SupplierSettlementDto(
    string? Terms,
    DateOnly? StartDate,
    DateOnly? EndDate,
    DateOnly? PaymentDate,
    decimal? MinimumWeightLbs,
    decimal? TotalAmount,
    decimal? TotalAmountByPaymentDate,
    int? ChargebackExpensesEffective,
    int? ChargebackExpensesPayment,
    int? DeadFreightExpensesEffective,
    int? DeadFreightExpensesPayment,
    int? AdjustmentExpensesEffective,
    int? AdjustmentExpensesPayment,
    int? AdvanceExpensesEffective,
    int? AdvanceExpensesPayment);

/// <summary>The Consumer Price Sheet row the supplier's target pricing uses. Null means empty in Quickbase.</summary>
/// <param name="RelatedTargetPrice">Field 343: the price sheet row's Record ID#.</param>
/// <param name="ConsumerAccount">Field 344, "Target Price - Consumer - Account" (lookup).</param>
/// <param name="RelatedMaterial">Field 357 (lookup Record ID#).</param>
/// <param name="TargetCostOfFreight">Field 351 (currency): Target Freight Cost / Target FR/UOM.</param>
/// <param name="TargetOfferMargin">Field 353 (currency): consumer price less freight and offer.</param>
public sealed record SupplierTargetPricingDto(
    int? RelatedTargetPrice,
    string? ConsumerAccount,
    int? RelatedMaterial,
    decimal? TargetCostOfFreight,
    decimal? TargetOfferMargin);

/// <param name="Source">
/// <c>Cache</c>, <c>Quickbase</c> (fetched just now), <c>StaleCache</c> (Quickbase
/// failed; an older copy was served) or <c>None</c> (nothing was fetched: the
/// caller's supplier scope is empty).
/// </param>
/// <param name="FetchedAt">When the data was fetched from Quickbase.</param>
public sealed record DataFreshness(string Source, DateTimeOffset FetchedAt);

public sealed record SupplierResponse(SupplierDto Supplier, DataFreshness Freshness);

/// <summary>The supplier fields needed by the linked-supplier portal, excluding staff-only CRM and pricing data.</summary>
public sealed record SupplierPortalDto(
    int RecordId,
    string? Account,
    string? StreetAddress,
    string? City,
    string? State,
    string? ZipCode,
    PaymentTerms? PaymentTerms,
    SupplierPortalRepDto? ScrapGoRep);

public sealed record SupplierPortalRepDto(string? Email, string? Name);

public sealed record SupplierPortalResponse(SupplierPortalDto Supplier, DataFreshness Freshness);

/// <summary>A supplier's call and prospect status (Quickbase Suppliers table). Null means empty in Quickbase.</summary>
/// <param name="ContactWithDecisionMakerMade">Field 197, "Contact with Decision Maker Has Been Made" (text).</param>
/// <param name="ProspectStatus">Field 192 (text).</param>
/// <param name="LastCallResult">Field 193 (dropdown); null when empty or not a known value.</param>
/// <param name="SupplierObjection">Field 236, "Supplier Objections" (dropdown); null when empty or not a known value.</param>
/// <param name="CallBackDate">Field 181 (date/time).</param>
/// <param name="ObjectionExplained">Field 238 (text).</param>
/// <param name="CallNotes">Field 97 (text).</param>
public sealed record SupplierCallProspectStatusDto(
    int RecordId,
    string? ContactWithDecisionMakerMade,
    string? ProspectStatus,
    LastCallResult? LastCallResult,
    SupplierObjection? SupplierObjection,
    DateTimeOffset? CallBackDate,
    string? ObjectionExplained,
    string? CallNotes);

/// <summary>
/// What a supplier's yard can do (Quickbase Suppliers table). Every field is a
/// Quickbase checkbox; null only if Quickbase sent no value.
/// </summary>
/// <param name="CrusherOnSite">Field 65, "Crusher on Site?".</param>
/// <param name="LoggerOnSite">Field 186, "Logger on Site?".</param>
/// <param name="LoadFlatbeds">Field 78, "Load Flatbeds?".</param>
/// <param name="LoadDumps">Field 182, "Load Dumps?".</param>
/// <param name="MobileCrusher">Field 225, "Mobile Crusher".</param>
/// <param name="CanExport">Field 204, "Can Export?".</param>
/// <param name="HasGaylordBoxes">Field 205, "Has Gaylord Boxes?".</param>
/// <param name="BalerOnSite">Field 185, "Baler on Site?".</param>
/// <param name="HasScale">Field 359, "Has Scale?".</param>
/// <param name="LoadVanTrailers">Field 183, "Load Van Trailers?".</param>
/// <param name="HasLoadWrap">Field 187, "Has Load Wrap?".</param>
/// <param name="UsesOwnTrucks">Field 184, "Use Own Trucks?".</param>
/// <param name="RailAccess">Field 230, "Rail Access".</param>
public sealed record SupplierYardCapabilitiesDto(
    int RecordId,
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

public sealed record SupplierYardCapabilitiesResponse(SupplierYardCapabilitiesDto YardCapabilities, DataFreshness Freshness);

/// <summary>
/// A supplier's target pricing for Progress Rail (Quickbase Suppliers table,
/// "Target Pricing — Progress Rail"). Currency and numeric fields are decimals;
/// null means empty in Quickbase.
/// </summary>
/// <param name="TargetMaterial">Field 352 (text).</param>
/// <param name="TargetBreakEven">Field 342 (currency).</param>
/// <param name="TargetOffer">Field 336 (currency).</param>
/// <param name="TargetUom">Field 337, "Target UOM" (text).</param>
/// <param name="TrucksPerWeek">Field 339, "Trucks / Week" (numeric).</param>
/// <param name="TargetFreightPerUom">Field 340, "Target FR/UOM" (numeric).</param>
/// <param name="TargetFreightCost">Field 341 (currency).</param>
/// <param name="TargetConsumerPrice">Field 346 (currency).</param>
/// <param name="PriceInNetTons">Field 345 (currency).</param>
/// <param name="PriceInLbs">Field 347, "Price in LBS" (currency).</param>
/// <param name="PriceInCwt">Field 348, "Price in CWT" (currency).</param>
/// <param name="PriceInGrossTons">Field 349 (currency).</param>
/// <param name="TargetPoNumber">Field 358, "Target PO Number" (text).</param>
/// <param name="PriceChangeFromPrior">Field 363 (currency).</param>
/// <param name="Account">Field 8: the supplier's name (the pricing modal's header).</param>
/// <param name="RelatedTargetPrice">Field 343: the Consumer Price Sheet row the prices come from.</param>
/// <param name="TargetConsumerAccount">Field 344 (lookup): the consumer the target price is for, e.g. "MetalX - Delta".</param>
/// <param name="TargetCostOfFreight">Field 351 (currency, formula): Target Freight Cost / Target FR/UOM, per UOM.</param>
/// <param name="TargetOfferMargin">Field 353 (currency, formula): Target Break Even less Target Offer, per UOM.</param>
public sealed record SupplierTargetPricingProgressRailDto(
    int RecordId,
    string? TargetMaterial,
    decimal? TargetBreakEven,
    decimal? TargetOffer,
    string? TargetUom,
    decimal? TrucksPerWeek,
    decimal? TargetFreightPerUom,
    decimal? TargetFreightCost,
    decimal? TargetConsumerPrice,
    decimal? PriceInNetTons,
    decimal? PriceInLbs,
    decimal? PriceInCwt,
    decimal? PriceInGrossTons,
    string? TargetPoNumber,
    decimal? PriceChangeFromPrior,
    string? Account = null,
    int? RelatedTargetPrice = null,
    string? TargetConsumerAccount = null,
    decimal? TargetCostOfFreight = null,
    decimal? TargetOfferMargin = null);

public sealed record SupplierTargetPricingProgressRailResponse(
    SupplierTargetPricingProgressRailDto TargetPricingProgressRail, DataFreshness Freshness);

/// <summary>
/// One of a supplier's in-stock items for Materials Pricing (Quickbase In-Stock
/// Items table <c>bscpxjrw3</c>). Dropdowns are exact text; null means empty in
/// Quickbase (or dropdown text that isn't a known value).
/// </summary>
/// <param name="RecordId">Field 3, the item's Record ID#.</param>
/// <param name="RelatedSupplier">Field 15: the supplier's Record ID#.</param>
/// <param name="MaterialType">Field 6 (dropdown).</param>
/// <param name="Packaging">Field 10, shown as "Packaging" (dropdown).</param>
/// <param name="Prep">Field 10 again, shown as "Prep": always the same value as <paramref name="Packaging"/>.</param>
/// <param name="Weight">Field 7 (numeric).</param>
/// <param name="UnitOfMeasure">Field 8, "UOM" (dropdown).</param>
/// <param name="TargetOffer">Field 14 (currency).</param>
/// <param name="TruckType">Field 18 (dropdown).</param>
/// <param name="TrucksPerWeek">Field 20, "Trucks/WK" (numeric).</param>
/// <param name="Volume">Field 19 (numeric).</param>
public sealed record SupplierInStockItemDto(
    int RecordId,
    int? RelatedSupplier,
    MaterialType? MaterialType,
    Preparation? Packaging,
    Preparation? Prep,
    decimal? Weight,
    UnitOfMeasure? UnitOfMeasure,
    decimal? TargetOffer,
    TruckType? TruckType,
    decimal? TrucksPerWeek,
    decimal? Volume);

/// <param name="SupplierRecordId">The supplier the items belong to.</param>
/// <param name="Items">Every in-stock item of the supplier; empty when it has none.</param>
public sealed record SupplierInStockItemsResponse(
    int SupplierRecordId, IReadOnlyList<SupplierInStockItemDto> Items, DataFreshness Freshness);

/// <summary>One contact of a supplier (Quickbase Contacts table <c>br8imsxs2</c>). Null means empty in Quickbase.</summary>
/// <param name="RecordId">Field 3, the contact's Record ID#.</param>
/// <param name="RelatedSupplier">Field 29: the supplier's Record ID#.</param>
/// <param name="LastName">Field 20 (text).</param>
/// <param name="FirstName">Field 18 (text).</param>
/// <param name="Title">Field 25 (text).</param>
/// <param name="Phone">Field 22 (text).</param>
/// <param name="Cell">Field 15 (text).</param>
/// <param name="Email">Field 17 (text).</param>
/// <param name="Notes">Field 21 (text).</param>
/// <param name="IsMain">Field 46, "Main?" (checkbox).</param>
public sealed record SupplierContactDto(
    int RecordId,
    int? RelatedSupplier,
    string? LastName,
    string? FirstName,
    string? Title,
    string? Phone,
    string? Cell,
    string? Email,
    string? Notes,
    bool? IsMain);

/// <param name="SupplierRecordId">The supplier the contacts belong to.</param>
/// <param name="Contacts">Every contact of the supplier: the main contact first, then by last and first name. Empty when it has none.</param>
public sealed record SupplierContactsResponse(
    int SupplierRecordId, IReadOnlyList<SupplierContactDto> Contacts, DataFreshness Freshness);

/// <summary>One call note of a supplier (Quickbase Call Notes table <c>br8tgw3tp</c>).</summary>
/// <param name="RecordId">Field 3, the note's Record ID#.</param>
/// <param name="DateCreated">Field 1, Quickbase's built-in Date Created (UTC).</param>
/// <param name="Notes">Field 17 (text).</param>
/// <param name="RelatedSupplier">Field 19: the supplier's Record ID#.</param>
public sealed record SupplierCallNoteDto(int RecordId, DateTimeOffset? DateCreated, string? Notes, int? RelatedSupplier);

/// <param name="SupplierRecordId">The supplier the notes belong to.</param>
/// <param name="Notes">Every call note of the supplier, newest first; empty when it has none.</param>
public sealed record SupplierCallNotesHistoryResponse(
    int SupplierRecordId, IReadOnlyList<SupplierCallNoteDto> Notes, DataFreshness Freshness);

/// <summary>
/// One ITS dispatch record linked to a supplier (Quickbase ITS Dispatch Records
/// table <c>bspsb9kpm</c>). Null means empty in Quickbase.
/// </summary>
/// <param name="RecordId">Field 3, the dispatch record's Record ID#.</param>
/// <param name="LoadNumber">Field 6, "Load #" (text).</param>
/// <param name="Consumer">
/// Field 241 with fields 432 and 433, formatted as "Consumer - City, State"
/// (parts left out when empty).
/// </param>
/// <param name="ConsumerCity">Field 432 (text).</param>
/// <param name="ConsumerState">Field 433 (text).</param>
/// <param name="CarrierDriver">Field 28, "Carrier/Driver" (text).</param>
/// <param name="Material">Field 508 (text).</param>
/// <param name="Weight">Field 378 (numeric).</param>
/// <param name="ShipDate">Field 14 (date).</param>
/// <param name="DeliveryDate">Field 15, "Del Date" (date).</param>
/// <param name="Status">Field 8 (dropdown); null when empty or not a known value.</param>
/// <param name="Supplier">Field 424: Supplier (Shipper - Supplier - Account).</param>
/// <param name="GoToSupplierUrl">Field 465: Go To Supplier (URL).</param>
/// <param name="ScaleTicketNumber">Field 502: Scale Ticket # on the form ("Receiving ID"; 501 is BOL #).</param>
/// <param name="ShipperPoNumbers">Field 21: Shipper PO Numbers.</param>
/// <param name="PickUpTime">Field 622: Pick Up Time, as stored (e.g. "1300").</param>
/// <param name="OriginationCity">Field 430: Origination City (Shipper - Supplier - City).</param>
/// <param name="OriginationState">Field 431: Origination State (Shipper - Supplier - State).</param>
/// <param name="EquipmentType">Field 41: Equipment Type (multiple choice).</param>
/// <param name="CarrierFee">Field 32: Carrier Fee (currency).</param>
/// <param name="TotalGrossWt">Field 496: Total GrossWt.</param>
/// <param name="TotalTareWt">Field 497: Total TareWt.</param>
/// <param name="TotalNetWt">Field 466: Total NetWt.</param>
/// <param name="SalePrice">Field 517: Sale Price ("Query Fetch Sale Price from Quotes").</param>
/// <param name="BuyPrice">Field 512: Buy Price ("Query Fetch Buy Price from Quotes").</param>
/// <param name="PaymentAmount">Field 386: Payment Amount (Buy Price x Purchase Weight in NT).</param>
/// <param name="PaymentDate">Field 572: Payment Date (honors Pay Date Override, 593).</param>
/// <param name="GrossProfit">Field 398: Gross Profit (currency).</param>
/// <param name="TotalCommissions">Field 555: Total Commissions (currency).</param>
/// <param name="TotalFreightCommissionExpense">Field 607: Total Freight Commission Expense (currency).</param>
/// <param name="DeadFreight">Field 570: Dead Freight ("Dead Freight Lump Sum Distributed").</param>
/// <param name="PayDateOverride">Field 593: Pay Date Override.</param>
/// <param name="WeightInGt">Field 379: Weight in GT (unrounded).</param>
/// <param name="DeadFreightRequirements">Field 559: Dead Freight Requirements (text formula "True"/"False").</param>
/// <param name="TotalDeadFreightViaCietrade">Field 556: Total Dead Freight via Cietrade (currency).</param>
/// <param name="DeadFreightChargeExceptions">Field 579: Dead Freight Charge Exceptions (multiple choice).</param>
/// <param name="SupplierIsDeadFreightExempt">Field 580: Supplier is Dead Freight Exempt (checkbox).</param>
/// <param name="MinimumWeight">Field 563: Minimum Weight ("Query Fetch Min Weight from Quotes").</param>
/// <param name="TotalGrossSalesRevenue">Field 445: Total Gross Sales Revenue (currency).</param>
/// <param name="PaymentStatus">
/// Derived from <paramref name="Status"/> and <paramref name="PaymentDate"/> by
/// <see cref="SupplierPaymentService.ClassifyPayment"/>: Paid when the Payment Date is today or
/// earlier (ITS Dispatch has no paid flag); NotApplicable when the status isn't counted (e.g. Pending).
/// </param>
public sealed record SupplierDispatchRecordDto(
    int RecordId,
    string? LoadNumber,
    string? Consumer,
    string? ConsumerCity,
    string? ConsumerState,
    string? CarrierDriver,
    string? Material,
    decimal? Weight,
    DateOnly? ShipDate,
    DateOnly? DeliveryDate,
    DispatchStatus? Status,
    string? Supplier,
    string? GoToSupplierUrl,
    string? ScaleTicketNumber,
    string? ShipperPoNumbers,
    string? PickUpTime,
    string? OriginationCity,
    string? OriginationState,
    string? EquipmentType,
    decimal? CarrierFee,
    decimal? TotalGrossWt,
    decimal? TotalTareWt,
    decimal? TotalNetWt,
    decimal? SalePrice,
    decimal? BuyPrice,
    decimal? PaymentAmount,
    DateOnly? PaymentDate,
    decimal? GrossProfit,
    decimal? TotalCommissions,
    decimal? TotalFreightCommissionExpense,
    decimal? DeadFreight,
    DateOnly? PayDateOverride,
    decimal? WeightInGt,
    bool? DeadFreightRequirements,
    decimal? TotalDeadFreightViaCietrade,
    string? DeadFreightChargeExceptions,
    bool? SupplierIsDeadFreightExempt,
    decimal? MinimumWeight,
    decimal? TotalGrossSalesRevenue,
    PaymentStatus? PaymentStatus = null);

/// <param name="SupplierRecordId">The supplier the dispatch records are linked to.</param>
/// <param name="DispatchRecords">Every linked dispatch record, newest ship date first; empty when there are none.</param>
public sealed record SupplierDispatchRecordsResponse(
    int SupplierRecordId, IReadOnlyList<SupplierDispatchRecordDto> DispatchRecords, DataFreshness Freshness);

/// <summary>Load fields exposed to a supplier for their own portal's history and payment views.</summary>
public sealed record SupplierPortalDispatchRecordDto(
    int RecordId,
    string? LoadNumber,
    string? Consumer,
    string? Material,
    decimal? Weight,
    DateOnly? ShipDate,
    DateOnly? DeliveryDate,
    DispatchStatus? Status,
    string? ScaleTicketNumber,
    string? ShipperPoNumbers,
    string? EquipmentType,
    decimal? PaymentAmount,
    DateOnly? PaymentDate,
    PaymentStatus? PaymentStatus);

public sealed record SupplierPortalDispatchRecordsResponse(
    int SupplierRecordId,
    IReadOnlyList<SupplierPortalDispatchRecordDto> DispatchRecords,
    DataFreshness Freshness);

/// <summary>
/// The supplier Dashboard's stats, worked out from its delivered ITS Dispatch loads.
/// Sums are 0 when no load qualifies; the nullable values are null when there's no data.
/// </summary>
/// <param name="RelatedSupplierId">The supplier (ITS Dispatch field 366).</param>
/// <param name="AsOf">Today in the business time zone, which the stats are relative to.</param>
/// <param name="TotalPaidYtd">Payment Amount (386) of loads whose Payment Date (572) is from Jan 1 to today.</param>
/// <param name="PaidYtdCount">How many loads <paramref name="TotalPaidYtd"/> covers.</param>
/// <param name="PendingPaymentAmount">Payment Amount (386) of loads whose Payment Date (572) is after today or empty.</param>
/// <param name="PendingPaymentCount">How many loads <paramref name="PendingPaymentAmount"/> covers.</param>
/// <param name="LoadsLast90Days">Loads with a Del Date (15) in the last 90 days.</param>
/// <param name="DeliveredBefore90Days">Loads with an older Del Date (15).</param>
/// <param name="DeliveredLast90DaysAmount">Payment Amount (386) of the <paramref name="LoadsLast90Days"/> loads.</param>
/// <param name="DeliveredBefore90DaysAmount">Payment Amount (386) of the <paramref name="DeliveredBefore90Days"/> loads.</param>
/// <param name="CurrentOffer">The supplier's target consumer price, else the latest load's Buy Price (512).</param>
/// <param name="CurrentOfferSource"><c>supplierTarget</c> or <c>lastLoadBuyPrice</c>; null with no offer.</param>
/// <param name="LastDeliveredDate">The latest load's Del Date.</param>
/// <param name="LastLoadNumber">The latest load's Load # (6).</param>
/// <param name="Freshness">The least fresh of the reads (supplier and every page of loads).</param>
public sealed record SupplierDashboardStatsDto(
    int RelatedSupplierId,
    DateOnly AsOf,
    decimal TotalPaidYtd,
    int PaidYtdCount,
    decimal PendingPaymentAmount,
    int PendingPaymentCount,
    int LoadsLast90Days,
    int DeliveredBefore90Days,
    decimal DeliveredLast90DaysAmount,
    decimal DeliveredBefore90DaysAmount,
    decimal? CurrentOffer,
    string? CurrentOfferSource,
    DateOnly? LastDeliveredDate,
    string? LastLoadNumber,
    DataFreshness Freshness);

/// <summary>
/// A supplier's most recent activity (Quickbase Call Notes table <c>br8tgw3tp</c>,
/// newest Date Created first). Null means empty in Quickbase.
/// </summary>
/// <param name="RecordId">Field 3, the activity's Record ID# (numeric).</param>
/// <param name="SupplierId">Field 19: the supplier's Record ID# (numeric).</param>
/// <param name="SupplierAssignedTo">Field 57 (text).</param>
/// <param name="LastReassigned">Field 1, Quickbase's built-in Date Created (UTC).</param>
public sealed record SupplierLatestActivityDto(int RecordId, int? SupplierId, string? SupplierAssignedTo, DateTimeOffset? LastReassigned);

/// <summary>
/// A supplier's Other Prospect Information (Documents &amp; Other): fields from the
/// Quickbase Suppliers table plus its most recent activity. Null means empty in Quickbase.
/// </summary>
/// <param name="LeadSource">Field 77 (text).</param>
/// <param name="LastReassignedSupplier">Field 152, "Last Reassigned Supplier" (text).</param>
/// <param name="LastModifiedBy">Field 175 (text).</param>
/// <param name="RelatedSupplierOffice">Field 157, "Related Supplier (Office)" (text).</param>
/// <param name="OutOfBusiness">Field 215, "Out of Business?" (checkbox); null only if Quickbase sent no value.</param>
/// <param name="LatestActivity">The supplier's most recent activity; null when it has none.</param>
public sealed record SupplierOtherProspectInformationDto(
    int RecordId,
    string? LeadSource,
    string? LastReassignedSupplier,
    string? LastModifiedBy,
    string? RelatedSupplierOffice,
    bool? OutOfBusiness,
    SupplierLatestActivityDto? LatestActivity);

/// <param name="Freshness">The less fresh of the two Quickbase reads (supplier and latest activity).</param>
public sealed record SupplierOtherProspectInformationResponse(
    SupplierOtherProspectInformationDto OtherProspectInformation, DataFreshness Freshness);

public sealed record SupplierCallProspectStatusResponse(SupplierCallProspectStatusDto CallProspectStatus, DataFreshness Freshness);

/// <summary>A supplier list item; does not include the full internal supplier record.</summary>
public sealed record SupplierListItemDto(
    int RecordId,
    string? Account,
    string? City,
    string? State,
    int? TotalActivities);

/// <param name="Items">Supplier list summaries; use the internal detail or portal endpoint for a record.</param>
public sealed record SupplierListResponse(
    IReadOnlyList<SupplierListItemDto> Items, int Skip, int Top, int TotalRecords, DataFreshness Freshness);
