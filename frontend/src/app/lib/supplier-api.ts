// Typed wrappers around the ScrapGo.Core.Api supplier endpoints.
//
// Every call goes through `apiClient.fetchWithAuth`, which attaches the bearer
// token and throws `ApiError` (with the backend's ProblemDetails `reason`) on
// failure. This module holds no React state — see `useSupplierQueries` for hooks.
//
// Supplier reads are split into internal detail routes and scoped portal routes.

import { apiClient } from './api-client'

/* -------------------------------------------------------------------------- */
/*  Quickbase field metadata (Suppliers table bqrcgnatz)                      */
/* -------------------------------------------------------------------------- */

/**
 * Suppliers-table field ids whose Quickbase `type` is `rich-text` — the fields
 * that store HTML meant to be rendered in the cell (e.g. a colored status chip
 * or a "Delete" button). Everything else is plain text/number/checkbox/user.
 *
 * Derived from the `fields` block Quickbase returns in every query response
 * (`response.fields[] = { id, label, type, properties }`). We can't read that
 * block from here yet, so the ids are pinned here; keep in sync if the table
 * changes. Rendered (sanitized) via `<RichText richText />`.
 *
 * | Id  | Quickbase label          | DTO field                      |
 * | --- | ------------------------ | ------------------------------ |
 * | 192 | Color Status             | `prospectStatus`               |
 * | 197 | Text Connected           | `contactWithDecisionMakerMade` |
 */
export const RICH_TEXT_FIELD_IDS = [192, 197] as const

/* -------------------------------------------------------------------------- */
/*  DTOs (mirror the backend contracts)                                       */
/* -------------------------------------------------------------------------- */

/** A Quickbase user, e.g. who a lead is assigned to. */
export interface SupplierUser {
    id: string | null
    email: string | null
    name: string | null
}

/**
 * Dead freight (Quickbase field 321, a checkbox). Sent and accepted by name:
 * `'Exempt'` is unchecked, `'NotExempt'` is checked. Labels come from the
 * dead-freight catalog.
 */
export type DeadFreightValue = 'Exempt' | 'NotExempt'

/** One supplier's details from the Quickbase Suppliers table. Null means empty in Quickbase. */
export interface SupplierDetail {
    recordId: number
    account: string | null
    streetAddress: string | null
    city: string | null
    state: string | null
    country: string | null
    zipCode: string | null
    mainContactPhone: string | null
    mainContactNames: string[]
    paymentTerms: string | null
    mainEmail: string | null
    leadAssignedTo: SupplierUser | null
    relevantConsumerDistances: number | null
    inStockItemRecords: string | null
    totalActivities: number | null
    targetConsumerPrice: number | null
    deliveredLast90Days: number | null
    deliveredBefore90Days: number | null
    /** Quickbase field 321, a checkbox: `'Exempt'` (unchecked) or `'NotExempt'` (checked). */
    deadFreight: DeadFreightValue | null
    // The rest of the Suppliers table, grouped (see SupplierContracts.cs for field ids).
    profile: SupplierProfile
    address: SupplierAddress
    lead: SupplierLead
    mainContact: SupplierMainContact
    relatedContact: SupplierRelatedContact
    activity: SupplierActivitySummary
    deals: SupplierDealSummary
    distances: SupplierDistanceSummary
    shipping: SupplierShippingSummary
    settlement: SupplierSettlement
    targetPricing: SupplierTargetPricing
    /** The same as the `…/call-prospect-status` endpoint's. */
    callProspectStatus: SupplierCallProspectStatus
    /** The same as the `…/yard-capabilities` endpoint's. */
    yardCapabilities: SupplierYardCapabilities
    /** The same as the `…/target-pricing-progress-rail` endpoint's. */
    targetPricingProgressRail: SupplierTargetPricingProgressRail
}

/** Company details, identifiers and record housekeeping. Dates are ISO 8601 (UTC). */
export interface SupplierProfile {
    companyType: string | null
    alternativeName: string | null
    phone: string | null
    companyPhone: string | null
    alternatePhone: string | null
    localPhone: string | null
    website: string | null
    street2: string | null
    provinceOfCanada: string | null
    salesRegion: string | null
    latitude: number | null
    longitude: number | null
    dotNumber: string | null
    federalTaxId: string | null
    headquarters: boolean | null
    relatedSupplierParent: number | null
    supplierParentName: string | null
    currentCustomer: boolean | null
    houseAccount: string | null
    goodSupplier: boolean | null
    accountNameMisspelled: boolean | null
    outOfBusiness: boolean | null
    removedFromAllReports: boolean | null
    relatedSupplierOffice: string | null
    rentsMobileCrusher: boolean | null
    needsMobileCrusher: boolean | null
    shredderProvidesMobileCrushing: boolean | null
    bubbleId: string | null
    cietradeId: number | null
    oldRecordId: number | null
    keyword: string | null
    lkqCompanyNumberFormula: string | null
    lkqCompanyNo: string | null
    lkqPlantManagerEmail: string | null
    isPyp: boolean | null
    pypNamingConvention: string | null
    dateCreated: string | null
    dateModified: string | null
    recordOwner: SupplierUser | null
    lastModifiedBy: SupplierUser | null
}

/** The "New QB Address Field" (294), part by part. */
export interface SupplierAddress {
    street1: string | null
    street2: string | null
    city: string | null
    region: string | null
    postalCode: string | null
    country: string | null
}

/** Lead and call workflow. Dropdowns are exact Quickbase text; dates are `YYYY-MM-DD`, date/times ISO 8601. */
export interface SupplierLead {
    leadSource: string | null
    stage: string | null
    /** Field 191: Shipping, dormant, Scrap Hauls, New Prospect, Viable, Sam, Consumer, Delete, Out or undefined. */
    stageFormula: string | null
    leadOwner: SupplierUser | null
    dateAssigned: string | null
    leadDescription: string | null
    latestLeadStatus: string | null
    okToAssign: boolean | null
    action: string | null
    infoQuality: string | null
    callStatus: string | null
    callDate: string | null
    followUpDate: string | null
    dayOfWeekToBeCalled: string | null
    callBackTomorrow: boolean | null
    lastCallStage: string | null
    relatedSupplierStatus: number | null
    supplierStatus: string | null
    supplierStatusDescription: string | null
    lastDateAccountReassigned: string | null
    lastDateReassigned: string | null
    firstDateContacted: string | null
    listOfAssigned: string[]
    listOfAssignedAms: string[]
}

/** Summaries of the supplier's contacts (main contact = Main? checked). */
export interface SupplierMainContact {
    firstNames: string[]
    lastNames: string[]
    emails: string[]
    phones: string[]
    mainContactMissing: boolean | null
    numberOfMainContacts: number | null
    mainContactsMissingEmail: number | null
    numberOfContacts: number | null
    contactsWithEmail: number | null
}

/** The Related Contact (field 82) and its lookups. */
export interface SupplierRelatedContact {
    recordId: number | null
    fullName: string | null
    firstName: string | null
    lastName: string | null
    email: string | null
    phone: string | null
    contactType: string | null
    minimumRecordId: number | null
}

/** Summaries of the supplier's activities (Call Notes table). */
export interface SupplierActivitySummary {
    activityRecords: number | null
    activitiesCurrentAm: number | null
    activitiesWithDecisionMaker: number | null
    activitiesWithNoContact: number | null
    callOrEmailActivities: number | null
    callActivities: number | null
    emailActivities: number | null
    callActivitiesWithEmptyNotes: number | null
    callActivitiesWithNotes: number | null
    viableActivities: number | null
    activitiesAssignedToOtherAm: number | null
    dealActivitiesWithoutDecisionMaker: number | null
    dateOfMostRecentCall: string | null
    mostRecentCallDate: string | null
    mostRecentCallNote: string[]
    lastDayOfWeekOfCall: string | null
    maximumDateCreated: string | null
    maximumDateModified: string | null
    latestSupplierStage: string[]
    latestDealActivityStatus: string[]
    latestDealStatus: string | null
}

/** Summaries of the supplier's deals and quotes. */
export interface SupplierDealSummary {
    numberOfDeals: number | null
    numberOfQuotes: number | null
    latestDealRecordId: number | null
    maximumDateModified: string | null
    dealsAssignedToOther: number | null
    dealAssignees: string[]
}

/** Summaries of the supplier's consumer distances. */
export interface SupplierDistanceSummary {
    consumersWithin500Miles: number | null
    consumerMilesUnder500: number | null
    totalDistanceMiles: number | null
    totalDistanceMilesUnder500: number | null
    zeroDistances: number | null
    sameStateZeroDistances: number | null
    relevantConsumerDistanceRecords: number | null
    distanceRecords: number | null
    missingDistances: number | null
}

/** ITS Dispatch, SSP and in-stock item summaries. */
export interface SupplierShippingSummary {
    firstDeliveryDate: string | null
    dispatchRecords: number | null
    dispatchRecordsWithCityMismatch: number | null
    shipperCities: string[]
    dailySspRecords: number | null
    /** Field 388: true when a purchase order may be requested. */
    canCreatePurchaseOrder: boolean | null
    inStockItemCount: number | null
    inStockItemsWithTruckType: number | null
    inStockMaterialTypes: string[]
}

/** Settlement statement inputs and totals (Cietrade expenses). */
export interface SupplierSettlement {
    terms: string | null
    startDate: string | null
    endDate: string | null
    paymentDate: string | null
    minimumWeightLbs: number | null
    totalAmount: number | null
    totalAmountByPaymentDate: number | null
    chargebackExpensesEffective: number | null
    chargebackExpensesPayment: number | null
    deadFreightExpensesEffective: number | null
    deadFreightExpensesPayment: number | null
    adjustmentExpensesEffective: number | null
    adjustmentExpensesPayment: number | null
    advanceExpensesEffective: number | null
    advanceExpensesPayment: number | null
}

/** The Consumer Price Sheet row the target pricing uses. */
export interface SupplierTargetPricing {
    relatedTargetPrice: number | null
    consumerAccount: string | null
    relatedMaterial: number | null
    targetCostOfFreight: number | null
    targetOfferMargin: number | null
}

/** Where the data came from: `Cache`, `Quickbase` (fetched just now) or `StaleCache`. */
export interface DataFreshness {
    source: 'Cache' | 'Quickbase' | 'StaleCache' | string
    fetchedAt: string
}

export interface SupplierListItem {
    recordId: number
    account: string | null
    city: string | null
    state: string | null
    totalActivities: number | null
}

export interface SupplierListResponse {
    items: SupplierListItem[]
    skip: number
    top: number
    totalRecords: number
    freshness: DataFreshness
}

export interface SupplierResponse {
    supplier: SupplierDetail
    freshness: DataFreshness
}

export interface SupplierPortalSupplier {
    recordId: number
    account: string | null
    streetAddress: string | null
    city: string | null
    state: string | null
    zipCode: string | null
    paymentTerms: string | null
    scrapGoRep: Pick<SupplierUser, 'email' | 'name'> | null
}

export interface SupplierPortalResponse {
    supplier: SupplierPortalSupplier
    freshness: DataFreshness
}

/** A supplier's call and prospect status (Quickbase Suppliers table). Null means empty in Quickbase. */
export interface SupplierCallProspectStatus {
    recordId: number
    /** Field 197, "Contact with Decision Maker Has Been Made" (text). */
    contactWithDecisionMakerMade: string | null
    /** Field 192 (text). */
    prospectStatus: string | null
    /** Field 193 (dropdown). Use the last-call-results catalog for a label. */
    lastCallResult: string | null
    /** Field 236, "Supplier Objections" (dropdown). Use the supplier-objections catalog for a label. */
    supplierObjection: string | null
    /** Field 181 (date/time, UTC). */
    callBackDate: string | null
    /** Field 238 (text). */
    objectionExplained: string | null
    /** Field 97 (text). */
    callNotes: string | null
}

export interface SupplierCallProspectStatusResponse {
    callProspectStatus: SupplierCallProspectStatus
    freshness: DataFreshness
}

/** What a supplier's yard can do. Every field is a checkbox; null only if Quickbase sent no value. */
export interface SupplierYardCapabilities {
    recordId: number
    /** Field 65, "Crusher on Site?". */
    crusherOnSite: boolean | null
    /** Field 186, "Logger on Site?". */
    loggerOnSite: boolean | null
    /** Field 78, "Load Flatbeds?". */
    loadFlatbeds: boolean | null
    /** Field 182, "Load Dumps?". */
    loadDumps: boolean | null
    /** Field 225, "Mobile Crusher". */
    mobileCrusher: boolean | null
    /** Field 204, "Can Export?". */
    canExport: boolean | null
    /** Field 205, "Has Gaylord Boxes?". */
    hasGaylordBoxes: boolean | null
    /** Field 185, "Baler on Site?". */
    balerOnSite: boolean | null
    /** Field 359, "Has Scale?". */
    hasScale: boolean | null
    /** Field 183, "Load Van Trailers?". */
    loadVanTrailers: boolean | null
    /** Field 187, "Has Load Wrap?". */
    hasLoadWrap: boolean | null
    /** Field 184, "Use Own Trucks?". */
    usesOwnTrucks: boolean | null
    /** Field 230, "Rail Access". */
    railAccess: boolean | null
}

export interface SupplierYardCapabilitiesResponse {
    yardCapabilities: SupplierYardCapabilities
    freshness: DataFreshness
}

/**
 * A supplier's target pricing for Progress Rail (Quickbase "Target Pricing —
 * Progress Rail"). Currency and numeric fields are decimals; null means empty.
 */
export interface SupplierTargetPricingProgressRail {
    recordId: number
    /** Field 352 (text). */
    targetMaterial: string | null
    /** Field 342 (currency). */
    targetBreakEven: number | null
    /** Field 336 (currency). */
    targetOffer: number | null
    /** Field 337, "Target UOM" (text). */
    targetUom: string | null
    /** Field 339, "Trucks / Week" (numeric). */
    trucksPerWeek: number | null
    /** Field 340, "Target FR/UOM" (numeric). */
    targetFreightPerUom: number | null
    /** Field 341 (currency). */
    targetFreightCost: number | null
    /** Field 346 (currency). */
    targetConsumerPrice: number | null
    /** Field 345 (currency). */
    priceInNetTons: number | null
    /** Field 347, "Price in LBS" (currency). */
    priceInLbs: number | null
    /** Field 348 (currency). */
    priceInCwt: number | null
    /** Field 349 (currency). */
    priceInGrossTons: number | null
    /** Field 358, "Target PO Number" (text). */
    targetPoNumber: string | null
    /** Field 363 (currency). */
    priceChangeFromPrior: number | null
    /** Field 8: the supplier's name (the pricing modal's header). */
    account: string | null
    /** Field 343: the Consumer Price Sheet row the prices come from. */
    relatedTargetPrice: number | null
    /** Field 344 (lookup): the consumer the target price is for, e.g. "MetalX - Delta". */
    targetConsumerAccount: string | null
    /** Field 351 (formula): Target Freight Cost / Target FR/UOM, per UOM. */
    targetCostOfFreight: number | null
    /** Field 353 (formula): Target Break Even less Target Offer, per UOM. */
    targetOfferMargin: number | null
}

export interface SupplierTargetPricingProgressRailResponse {
    targetPricingProgressRail: SupplierTargetPricingProgressRail
    freshness: DataFreshness
}

/** One contact for a supplier (Quickbase Contacts table). Null means empty in Quickbase. */
export interface SupplierContact {
    /** Quickbase Record ID# (field 3). */
    recordId: number
    /** Field 29, the supplier's record id this contact belongs to. */
    relatedSupplier: number | null
    /** Field 20. */
    lastName: string | null
    /** Field 18. */
    firstName: string | null
    /** Field 25. */
    title: string | null
    /** Field 22. */
    phone: string | null
    /** Field 15. */
    cell: string | null
    /** Field 17. */
    email: string | null
    /** Field 21. */
    notes: string | null
    /** Field 46, "Main?". The main contact is returned first. */
    isMain: boolean | null
}

export interface SupplierContactsResponse {
    supplierRecordId: number
    contacts: SupplierContact[]
    freshness: DataFreshness
}

/**
 * One in-stock item for a supplier (Quickbase In-Stock Items table). Currency
 * and numeric fields are decimals; null means empty. `packaging` and `prep` are
 * the same Quickbase field (10) and always carry the same value.
 */
export interface SupplierInStockItem {
    /** Quickbase Record ID# (field 3), the item's id. */
    recordId: number
    /** Field 15, the supplier's record id this item belongs to. */
    relatedSupplier: number | null
    /** Field 6. Use the material-types catalog for a label. */
    materialType: string | null
    /** Field 10 (Packaging). Use the preparations catalog for a label. */
    packaging: string | null
    /** Field 10 (Prep), the same value as `packaging`. */
    prep: string | null
    /** Field 7. */
    weight: number | null
    /** Field 8. Use the units-of-measure catalog for a label. */
    unitOfMeasure: string | null
    /** Field 14 (currency). */
    targetOffer: number | null
    /** Field 18. Use the truck-types catalog for a label. */
    truckType: string | null
    /** Field 20. */
    trucksPerWeek: number | null
    /** Field 19. */
    volume: number | null
}

export interface SupplierInStockItemsResponse {
    supplierRecordId: number
    items: SupplierInStockItem[]
    freshness: DataFreshness
}

/** One call note for a supplier (Quickbase Call Notes table). Newest first. */
export interface SupplierCallNote {
    /** Quickbase Record ID# (field 3), the note's id. */
    recordId: number
    /** Field 1 (date/time, UTC). */
    dateCreated: string | null
    /** Field 17. */
    notes: string | null
    /** Field 19, the supplier's record id this note belongs to. */
    relatedSupplier: number | null
}

export interface SupplierCallNotesHistoryResponse {
    supplierRecordId: number
    notes: SupplierCallNote[]
    freshness: DataFreshness
}

/**
 * Where a load's supplier payment stands. Derived by the backend from the load's
 * status and Payment Date (ITS Dispatch records no actual payments), so `Paid`
 * means the Payment Date is today or earlier in the business time zone.
 */
export type PaymentStatus = 'Paid' | 'Scheduled' | 'Unscheduled' | 'NotApplicable'

/**
 * One ITS dispatch record linked to a supplier (Quickbase ITS Dispatch Records
 * table `bspsb9kpm`). Null means empty in Quickbase. Dates are `yyyy-MM-dd`.
 */
export interface SupplierDispatchRecord {
    /** Quickbase Record ID# (field 3), the dispatch record's id. */
    recordId: number
    /** Field 6, "Load #". */
    loadNumber: string | null
    /** Field 241 with 432 and 433, formatted as "Consumer - City, State" (empty parts left out). */
    consumer: string | null
    /** Field 432. */
    consumerCity: string | null
    /** Field 433. */
    consumerState: string | null
    /** Field 28, "Carrier/Driver". */
    carrierDriver: string | null
    /** Field 508. */
    material: string | null
    /** Field 378. */
    weight: number | null
    /** Field 14, `yyyy-MM-dd`. */
    shipDate: string | null
    /** Field 15, "Del Date", `yyyy-MM-dd`. */
    deliveryDate: string | null
    /** Field 8. Use the dispatch-statuses catalog for a label; null when empty or unknown. */
    status: string | null
    /** Field 424, Supplier (Shipper - Supplier - Account). */
    supplier: string | null
    /** Field 465, Go To Supplier (URL). */
    goToSupplierUrl: string | null
    /** Field 502, Scale Ticket # on the form. */
    scaleTicketNumber: string | null
    /** Field 21, Shipper PO Numbers. */
    shipperPoNumbers: string | null
    /** Field 622, Pick Up Time, as stored (e.g. "1300"). */
    pickUpTime: string | null
    /** Field 430, Origination City. */
    originationCity: string | null
    /** Field 431, Origination State. */
    originationState: string | null
    /** Field 41, Equipment Type (multiple choice). */
    equipmentType: string | null
    /** Field 32, Carrier Fee. */
    carrierFee: number | null
    /** Field 496, Total Gross Weight. */
    totalGrossWt: number | null
    /** Field 497, Total Tare Weight. */
    totalTareWt: number | null
    /** Field 466, Total Net Weight. */
    totalNetWt: number | null
    /** Field 517, Sale Price. */
    salePrice: number | null
    /** Field 512, Buy Price. */
    buyPrice: number | null
    /** Field 386, Payment Amount (Buy Price x Purchase Weight in NT). */
    paymentAmount: number | null
    /** Field 572, Payment Date (honors Pay Date Override, 593). `yyyy-MM-dd`. */
    paymentDate: string | null
    /** Field 398, Gross Profit. */
    grossProfit: number | null
    /** Field 555, Total Commissions. */
    totalCommissions: number | null
    /** Field 607, Total Freight Commission Expense. */
    totalFreightCommissionExpense: number | null
    /** Field 570, Dead Freight (lump sum distributed). */
    deadFreight: number | null
    /** Field 593, Pay Date Override. `yyyy-MM-dd`. */
    payDateOverride: string | null
    /** Field 379, Weight in GT (unrounded). */
    weightInGt: number | null
    /** Field 559, Dead Freight Requirements (text formula "True"/"False"). */
    deadFreightRequirements: boolean | null
    /** Field 556, Total Dead Freight via Cietrade. */
    totalDeadFreightViaCietrade: number | null
    /** Field 579, Dead Freight Charge Exceptions (multiple choice). */
    deadFreightChargeExceptions: string | null
    /** Field 580, Supplier is Dead Freight Exempt (checkbox). */
    supplierIsDeadFreightExempt: boolean | null
    /** Field 563, Minimum Weight. */
    minimumWeight: number | null
    /** Field 445, Total Gross Sales Revenue. */
    totalGrossSalesRevenue: number | null
    /** Derived from `status` and `paymentDate`; null when the backend couldn't classify the load. */
    paymentStatus: PaymentStatus | null
}

/** A supplier's linked ITS dispatch records, newest ship date first. Empty when there are none. */
export interface SupplierDispatchRecordsResponse {
    supplierRecordId: number
    dispatchRecords: SupplierDispatchRecord[]
    freshness: DataFreshness
}

export interface SupplierPortalDispatchRecord {
    recordId: number
    loadNumber: string | null
    consumer: string | null
    material: string | null
    weight: number | null
    shipDate: string | null
    deliveryDate: string | null
    status: string | null
    scaleTicketNumber: string | null
    shipperPoNumbers: string | null
    equipmentType: string | null
    paymentAmount: number | null
    paymentDate: string | null
    paymentStatus: PaymentStatus | null
}

export interface SupplierPortalDispatchRecordsResponse {
    supplierRecordId: number
    dispatchRecords: SupplierPortalDispatchRecord[]
    freshness: DataFreshness
}

/**
 * The supplier Dashboard's stats, worked out from its delivered ITS Dispatch loads.
 * Sums are 0 when no load qualifies; the nullable values are null when there's no
 * data (show "—", never $0.00).
 */
export interface SupplierDashboardStats {
    relatedSupplierId: number
    /** Today in the business time zone, `yyyy-MM-dd`. */
    asOf: string
    /** Payment Amount (386) of loads paid (572) from Jan 1 to today. */
    totalPaidYtd: number
    /** How many loads `totalPaidYtd` covers. */
    paidYtdCount: number
    /** Payment Amount (386) of loads with a Payment Date after today or none. */
    pendingPaymentAmount: number
    pendingPaymentCount: number
    /** Delivered loads with a Del Date (15) in the last 90 days. */
    loadsLast90Days: number
    deliveredBefore90Days: number
    /** Payment Amount (386) of the `loadsLast90Days` loads. */
    deliveredLast90DaysAmount: number
    /** Payment Amount (386) of the `deliveredBefore90Days` loads. */
    deliveredBefore90DaysAmount: number
    /** The supplier's target consumer price, else the latest load's Buy Price (512). */
    currentOffer: number | null
    currentOfferSource: 'supplierTarget' | 'lastLoadBuyPrice' | null
    /** `yyyy-MM-dd`. */
    lastDeliveredDate: string | null
    lastLoadNumber: string | null
    freshness: DataFreshness
}

/**
 * A supplier's most recent activity (Quickbase Call Notes table, newest Date
 * Created first). Null when the supplier has none.
 */
export interface SupplierLatestActivity {
    /** Quickbase Record ID# (field 3). */
    recordId: number
    /** Field 19, the supplier's record id this activity belongs to. */
    supplierId: number | null
    /** Field 57. */
    supplierAssignedTo: string | null
    /** Field 1, Quickbase's built-in Date Created (UTC). */
    lastReassigned: string | null
}

/**
 * A supplier's Other Prospect Information (Documents & Other): Suppliers-table
 * fields plus its most recent activity. Null means empty in Quickbase.
 */
export interface SupplierOtherProspectInformation {
    recordId: number
    /** Field 77. */
    leadSource: string | null
    /** Field 152, "Last Reassigned Supplier". */
    lastReassignedSupplier: string | null
    /** Field 175. */
    lastModifiedBy: string | null
    /** Field 157, "Related Supplier (Office)". */
    relatedSupplierOffice: string | null
    /** Field 215, "Out of Business?"; null only if Quickbase sent no value. */
    outOfBusiness: boolean | null
    /** The supplier's most recent activity; null when it has none. */
    latestActivity: SupplierLatestActivity | null
}

export interface SupplierOtherProspectInformationResponse {
    otherProspectInformation: SupplierOtherProspectInformation
    freshness: DataFreshness
}

/** One static dropdown option: the `value` a supplier response carries, and the `label` to show. */
export interface DropdownOption {
    value: string
    label: string
}

/* -------------------------------------------------------------------------- */
/*  Reads                                                                      */
/* -------------------------------------------------------------------------- */

/** The caller's suppliers with a name, sorted by name, one page at a time. */
export function listSuppliers(
    search?: string,
    skip: number = 0,
    top: number = 100
): Promise<SupplierListResponse> {
    const params = new URLSearchParams()
    if (search) params.append('search', search)
    params.append('skip', skip.toString())
    params.append('top', top.toString())

    return apiClient.fetchWithAuth<SupplierListResponse>(`/api/suppliers?${params.toString()}`)
}

/** One supplier by its Quickbase Record ID# (404 when it isn't in the caller's scope). */
export function getSupplier(recordId: number): Promise<SupplierResponse> {
    return apiClient.fetchWithAuth<SupplierResponse>(`/api/suppliers/${recordId}`)
}

/** One supplier's allowlisted fields for the linked-supplier portal. */
export function getSupplierPortal(recordId: number): Promise<SupplierPortalResponse> {
    return apiClient.fetchWithAuth<SupplierPortalResponse>(`/api/suppliers/portal/${recordId}`)
}

/** A supplier's call and prospect status. */
export function getSupplierCallProspectStatus(
    recordId: number
): Promise<SupplierCallProspectStatusResponse> {
    return apiClient.fetchWithAuth<SupplierCallProspectStatusResponse>(
        `/api/suppliers/${recordId}/call-prospect-status`
    )
}

/** A supplier's yard capabilities (all yes/no). */
export function getSupplierYardCapabilities(
    recordId: number
): Promise<SupplierYardCapabilitiesResponse> {
    return apiClient.fetchWithAuth<SupplierYardCapabilitiesResponse>(
        `/api/suppliers/${recordId}/yard-capabilities`
    )
}

/** A supplier's Target Pricing — Progress Rail. */
export function getSupplierTargetPricingProgressRail(
    recordId: number
): Promise<SupplierTargetPricingProgressRailResponse> {
    return apiClient.fetchWithAuth<SupplierTargetPricingProgressRailResponse>(
        `/api/suppliers/${recordId}/target-pricing-progress-rail`
    )
}

/** A supplier's contacts, main contact first. Empty when it has none. */
export function getSupplierContacts(recordId: number): Promise<SupplierContactsResponse> {
    return apiClient.fetchWithAuth<SupplierContactsResponse>(
        `/api/suppliers/${recordId}/contacts`
    )
}

/** A supplier's in-stock items. Empty when it has none. */
export function getSupplierInStockItems(
    recordId: number
): Promise<SupplierInStockItemsResponse> {
    return apiClient.fetchWithAuth<SupplierInStockItemsResponse>(
        `/api/suppliers/${recordId}/in-stock-items`
    )
}

/** A supplier's call notes history, newest first. Empty when it has none. */
export function getSupplierCallNotesHistory(
    recordId: number
): Promise<SupplierCallNotesHistoryResponse> {
    return apiClient.fetchWithAuth<SupplierCallNotesHistoryResponse>(
        `/api/suppliers/${recordId}/call-notes-history`
    )
}

/**
 * A supplier's linked ITS dispatch records, newest ship date first. Empty when there are none.
 *
 * `statuses` filters by a load status's exact text (e.g. `Delivered`); several are OR-ed.
 * Omit it for every status. Valid values come from `listDispatchStatusFilters()`.
 */
export function getSupplierLinkedDispatchRecords(
    recordId: number,
    statuses?: readonly string[]
): Promise<SupplierDispatchRecordsResponse> {
    const params = new URLSearchParams()
    for (const status of statuses ?? []) params.append('status', status)
    const query = params.toString()

    return apiClient.fetchWithAuth<SupplierDispatchRecordsResponse>(
        `/api/suppliers/${recordId}/linked-its-dispatch-records${query ? `?${query}` : ''}`
    )
}

/** The portal's load and payment fields; excludes internal cost and margin data. */
export function getSupplierPortalDispatchRecords(
    recordId: number,
    statuses?: readonly string[]
): Promise<SupplierPortalDispatchRecordsResponse> {
    const params = new URLSearchParams()
    for (const status of statuses ?? []) params.append('status', status)
    const query = params.toString()

    return apiClient.fetchWithAuth<SupplierPortalDispatchRecordsResponse>(
        `/api/suppliers/portal/${recordId}/linked-its-dispatch-records${query ? `?${query}` : ''}`
    )
}

/**
 * The supplier Dashboard's stats: paid YTD, pending payment, 90-day load counts and
 * dollar totals, current offer.
 *
 * `statuses` picks which load statuses are counted; several are OR-ed. Omit it to count
 * Delivered loads (the backend default). Valid values come from `listDispatchStatusFilters()`.
 */
export function getSupplierDashboardStats(
    recordId: number,
    statuses?: readonly string[]
): Promise<SupplierDashboardStats> {
    const params = new URLSearchParams()
    for (const status of statuses ?? []) params.append('status', status)
    const query = params.toString()

    return apiClient.fetchWithAuth<SupplierDashboardStats>(
        `/api/suppliers/${recordId}/dashboard-stats${query ? `?${query}` : ''}`
    )
}

/**
 * A supplier's Other Prospect Information (Documents & Other): lead source,
 * reassignment, office, out-of-business flag and most recent activity.
 */
export function getSupplierOtherProspectInformation(
    recordId: number
): Promise<SupplierOtherProspectInformationResponse> {
    return apiClient.fetchWithAuth<SupplierOtherProspectInformationResponse>(
        `/api/suppliers/${recordId}/other-prospect-information`
    )
}

/* -------------------------------------------------------------------------- */
/*  Dropdown catalogs (static reference data; any signed-in user)             */
/* -------------------------------------------------------------------------- */

/** Payment terms options. */
export function listPaymentTerms(): Promise<DropdownOption[]> {
    return apiClient.fetchWithAuth<DropdownOption[]>('/api/suppliers/payment-terms')
}

/** Dead freight options. */
export function listDeadFreight(): Promise<DropdownOption[]> {
    return apiClient.fetchWithAuth<DropdownOption[]>('/api/suppliers/dead-freight')
}

/** Last call result options. */
export function listLastCallResults(): Promise<DropdownOption[]> {
    return apiClient.fetchWithAuth<DropdownOption[]>('/api/suppliers/last-call-results')
}

/** Supplier objection options. */
export function listSupplierObjections(): Promise<DropdownOption[]> {
    return apiClient.fetchWithAuth<DropdownOption[]>('/api/suppliers/supplier-objections')
}

/** In-stock item material type options. */
export function listMaterialTypes(): Promise<DropdownOption[]> {
    return apiClient.fetchWithAuth<DropdownOption[]>('/api/suppliers/in-stock-items/material-types')
}

/** In-stock item unit-of-measure options. */
export function listUnitsOfMeasure(): Promise<DropdownOption[]> {
    return apiClient.fetchWithAuth<DropdownOption[]>(
        '/api/suppliers/in-stock-items/units-of-measure'
    )
}

/** In-stock item preparation (packaging / prep) options. */
export function listPreparations(): Promise<DropdownOption[]> {
    return apiClient.fetchWithAuth<DropdownOption[]>('/api/suppliers/in-stock-items/preparations')
}

/** In-stock item truck type options. */
export function listTruckTypes(): Promise<DropdownOption[]> {
    return apiClient.fetchWithAuth<DropdownOption[]>('/api/suppliers/in-stock-items/truck-types')
}

/** ITS dispatch record status options, in order. */
export function listDispatchStatuses(): Promise<DropdownOption[]> {
    return apiClient.fetchWithAuth<DropdownOption[]>(
        '/api/suppliers/linked-its-dispatch-records/statuses'
    )
}

/**
 * The statuses offered in the portal's status filter, in order: every status except
 * the Test ones. Each `value` can be passed as `statuses` to the dispatch-records and
 * dashboard-stats endpoints — prefer this over `listDispatchStatuses()` for a picker.
 */
export function listDispatchStatusFilters(): Promise<DropdownOption[]> {
    return apiClient.fetchWithAuth<DropdownOption[]>(
        '/api/suppliers/linked-its-dispatch-records/status-filters'
    )
}

/* -------------------------------------------------------------------------- */
/*  Reports (retired Qhuckbase-style n8n webhooks)                            */
/* -------------------------------------------------------------------------- */

/** The result of triggering a report. */
export interface ReportTriggerResult {
    reportName: string
    reportDate: string
    queued: boolean
    error: string | null
    detail: string | null
}

/** Trigger the Missing Invoice report for a date (defaults to today). */
export function triggerMissingInvoicesReport(date?: string): Promise<ReportTriggerResult> {
    const params = new URLSearchParams()
    if (date) params.set('date', date)
    const suffix = params.toString() ? `?${params.toString()}` : ''
    return apiClient.fetchWithAuth<ReportTriggerResult>(
        `/api/suppliers/reports/missing-invoices${suffix}`, { method: 'POST' }
    )
}

/** Trigger the Remittance report for a date (required). */
export function triggerRemittanceReport(date: string): Promise<ReportTriggerResult> {
    return apiClient.fetchWithAuth<ReportTriggerResult>(
        `/api/suppliers/reports/remittance?date=${encodeURIComponent(date)}`, { method: 'POST' }
    )
}

/* -------------------------------------------------------------------------- */
/*  Consumer Distances                                                        */
/* -------------------------------------------------------------------------- */

export type RadiusBasis = 'haversine' | 'route'

export interface ConsumerDistancePrice {
    buyPrice: number | null
    uom: string | null
    effectiveDate: string | null
    po: string | null
}

export interface ConsumerDistance {
    distanceRecordId: number
    relatedConsumer: number | null
    consumerAccount: string | null
    city: string | null
    state: string | null
    haversineMiles: number | null
    distanceMiles: number | null
    material: string | null
    buyPrice: number | null
    uom: string | null
    effectiveDate: string | null
    po: string | null
    prices: ConsumerDistancePrice[]
}

export interface ConsumerDistancesResponse {
    relatedSupplierId: number
    supplierAccount: string | null
    radiusMiles: number
    radiusBasis: RadiusBasis
    totalConsumers: number
    filteredCount: number
    page: number
    pageSize: number
    items: ConsumerDistance[]
    freshness: DataFreshness
}

export interface NumberRange {
    min: number
    max: number
}

export interface DateRange {
    min: string
    max: string
}

export interface ConsumerDistanceFilterOptions {
    relatedSupplierId: number
    radiusMiles: number
    radiusBasis: RadiusBasis
    states: string[]
    cities: string[]
    materials: string[]
    uoms: string[]
    pos: string[]
    haversineMiles: NumberRange | null
    distanceMiles: NumberRange | null
    buyPrice: NumberRange | null
    effectiveDate: DateRange | null
    withPriceCount: number
    withoutPriceCount: number
    freshness: DataFreshness
}

export interface ConsumerDistancesParams {
    search?: string
    consumer?: string
    city?: string
    state?: string
    minHaversine?: number
    maxHaversine?: number
    minDistance?: number
    maxDistance?: number
    material?: string
    minBuyPrice?: number
    maxBuyPrice?: number
    uom?: string
    effectiveFrom?: string
    effectiveTo?: string
    po?: string
    hasPrice?: boolean
    sortBy?: string
    sortDir?: 'asc' | 'desc'
    page?: number
    pageSize?: number
    radius?: number
    radiusBasis?: RadiusBasis
}

/** A supplier's consumers within a radius, filtered, searched, sorted and paged. */
export function getSupplierConsumerDistances(
    recordId: number,
    params: ConsumerDistancesParams = {}
): Promise<ConsumerDistancesResponse> {
    const searchParams = new URLSearchParams()
    for (const [key, value] of Object.entries(params)) {
        if (value !== undefined && value !== null && value !== '') {
            searchParams.append(key, String(value))
        }
    }
    const query = searchParams.toString()
    return apiClient.fetchWithAuth<ConsumerDistancesResponse>(
        `/api/suppliers/${recordId}/consumer-distances${query ? `?${query}` : ''}`
    )
}

/** Filter dropdown options and slider ranges for the same radius. */
export function getSupplierConsumerDistanceFilterOptions(
    recordId: number,
    radius?: number,
    radiusBasis?: RadiusBasis
): Promise<ConsumerDistanceFilterOptions> {
    const searchParams = new URLSearchParams()
    if (radius !== undefined) searchParams.append('radius', String(radius))
    if (radiusBasis !== undefined) searchParams.append('radiusBasis', radiusBasis)
    const query = searchParams.toString()
    return apiClient.fetchWithAuth<ConsumerDistanceFilterOptions>(
        `/api/suppliers/${recordId}/consumer-distances/filter-options${query ? `?${query}` : ''}`
    )
}

/* -------------------------------------------------------------------------- */
/*  Deal Opportunities                                                         */
/* -------------------------------------------------------------------------- */

export interface DealChoice {
    code: string
    label: string
    available: boolean
    requiresOtherText: boolean
}

export interface DealFormOptions {
    materialTypes: DealChoice[]
    packagings: DealChoice[]
    units: DealChoice[]
}

export interface SubmitDealRequest {
    materialType?: string
    materialTypeOther?: string
    quantity?: number
    unit?: string
    quantityText?: string
    packaging?: string
    readyToShipBy?: string
    askingPrice?: number
    askingPriceUnit?: string
    askingPriceText?: string
    notes?: string
}

export interface SubmitDealResponse {
    dealRecordId: number
    dealId: string | null
    supplierAccount: string | null
    status: string | null
    agentStatus: string | null
    inventoryLineCreated: boolean
    message: string
}

export interface DealListItem {
    recordId: number
    dealId: string | null
    relatedSupplier: number | null
    supplierAccount: string | null
    materialType: string | null
    quantity: number | null
    measurement: string | null
    preparation: string | null
    availability: string | null
    targetPrice: number | null
    summary: string | null
    status: string | null
    agentStatus: string | null
    dateCreated: string | null
}

export interface DealListResponse {
    items: DealListItem[]
    totalRecords: number
    skip: number
    top: number
    freshness: DataFreshness
}

export type SupplierDealListItem = Omit<DealListItem, 'summary' | 'agentStatus' | 'relatedSupplier'>

export interface SupplierDealListResponse {
    items: SupplierDealListItem[]
    totalRecords: number
    skip: number
    top: number
    freshness: DataFreshness
}

export interface SupplierDealListParams {
    skip?: number
    top?: number
}

export interface DealListParams {
    status?: string[]
    supplierId?: number
    dateFrom?: string
    dateTo?: string
    skip?: number
    top?: number
    sortBy?: string
    sortDir?: 'asc' | 'desc'
    search?: string
    since?: string
}

export function getDealFormOptions(): Promise<DealFormOptions> {
    return apiClient.fetchWithAuth<DealFormOptions>('/api/suppliers/deals/options')
}

export function submitDeal(
    recordId: number,
    request: SubmitDealRequest,
    idempotencyKey?: string
): Promise<SubmitDealResponse> {
    const headers: Record<string, string> = {}
    if (idempotencyKey) headers['Idempotency-Key'] = idempotencyKey
    return apiClient.fetchWithAuth<SubmitDealResponse>(`/api/suppliers/${recordId}/deals`, {
        method: 'POST',
        headers,
        body: JSON.stringify(request),
    })
}

export function listDeals(params: DealListParams = {}): Promise<DealListResponse> {
    const searchParams = new URLSearchParams()
    for (const [key, value] of Object.entries(params)) {
        if (value !== undefined && value !== null && value !== '' && Array.isArray(value) ? value.length > 0 : true) {
            if (Array.isArray(value)) {
                for (const v of value) searchParams.append(key, String(v))
            } else {
                searchParams.append(key, String(value))
            }
        }
    }
    const query = searchParams.toString()
    return apiClient.fetchWithAuth<DealListResponse>(`/api/suppliers/deals${query ? `?${query}` : ''}`)
}

export function listSupplierDeals(
    recordId: number,
    params: SupplierDealListParams = {}
): Promise<SupplierDealListResponse> {
    const searchParams = new URLSearchParams()
    if (params.skip !== undefined) searchParams.set('skip', String(params.skip))
    if (params.top !== undefined) searchParams.set('top', String(params.top))
    const query = searchParams.toString()
    return apiClient.fetchWithAuth<SupplierDealListResponse>(
        `/api/suppliers/${recordId}/deals${query ? `?${query}` : ''}`
    )
}

// ── Supplier writes (POST /api/suppliers, PUT /api/suppliers/{id}, PUT …/target-pricing-progress-rail) ──
// Needs suppliers.edit_all (or suppliers.edit_own for a linked supplier on the PUTs), behind the supplier_edit feature.
// Dropdowns take their exact Quickbase text; users are written by id. Read-only fields are ignored if sent.

/** The writable Target Pricing — Progress Rail fields; null clears. */
export interface SupplierTargetPricingProgressRailInput {
    targetOffer?: number | null
    /** NT, lbs, GT or CWT. */
    targetUom?: string | null
    trucksPerWeek?: number | null
    /** More than 0. */
    targetFreightPerUom?: number | null
    targetFreightCost?: number | null
}

type Group = Record<string, string | number | boolean | SupplierUserRef | null>

export interface SupplierUserRef {
    id: string
}

/**
 * Create/update body. Top-level fields are always replaced on update (account is required).
 * A group left out (or null) is untouched; a group sent replaces every field it lists (null clears).
 * Field names match SupplierDetail's groups.
 */
export interface SaveSupplierRequest {
    account: string
    streetAddress?: string | null
    city?: string | null
    /** Two-letter code ("OR" is accepted for Oregon). */
    state?: string | null
    /** "United States" or "Canada". */
    country?: string | null
    zipCode?: string | null
    paymentTerms?: string | null
    leadAssignedTo?: SupplierUserRef | null
    /** "Exempt" or "Not Exempt". */
    deadFreight?: string | null
    profile?: Group | null
    address?: Group | null
    lead?: Group | null
    relatedContact?: { recordId: number | null } | null
    settlement?: Group | null
    targetPricing?: { relatedTargetPrice: number | null } | null
    callProspectStatus?: { lastCallResult?: string | null; supplierObjection?: string | null; callBackDate?: string | null } | null
    yardCapabilities?: Record<string, boolean | null> | null
    targetPricingProgressRail?: SupplierTargetPricingProgressRailInput | null
}

export interface SupplierSavedResponse {
    recordId: number
    /** Null when the saved record couldn't be re-read (the write still stands). */
    supplier: SupplierDetail | null
    freshness: DataFreshness | null
}

export interface SupplierTargetPricingProgressRailSavedResponse {
    recordId: number
    targetPricingProgressRail: SupplierTargetPricingProgressRail | null
    freshness: DataFreshness | null
}

export function createSupplier(request: SaveSupplierRequest, idempotencyKey?: string): Promise<SupplierSavedResponse> {
    const headers: Record<string, string> = {}
    if (idempotencyKey) headers['Idempotency-Key'] = idempotencyKey
    return apiClient.fetchWithAuth<SupplierSavedResponse>('/api/suppliers', {
        method: 'POST',
        headers,
        body: JSON.stringify(request),
    })
}

export function updateSupplier(recordId: number, request: SaveSupplierRequest): Promise<SupplierSavedResponse> {
    return apiClient.fetchWithAuth<SupplierSavedResponse>(`/api/suppliers/${recordId}`, {
        method: 'PUT',
        body: JSON.stringify(request),
    })
}

export function updateSupplierTargetPricingProgressRail(
    recordId: number,
    request: SupplierTargetPricingProgressRailInput
): Promise<SupplierTargetPricingProgressRailSavedResponse> {
    return apiClient.fetchWithAuth<SupplierTargetPricingProgressRailSavedResponse>(
        `/api/suppliers/${recordId}/target-pricing-progress-rail`,
        { method: 'PUT', body: JSON.stringify(request) }
    )
}
