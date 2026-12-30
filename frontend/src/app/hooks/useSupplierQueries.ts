import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'

import {
    getSupplier,
    getSupplierPortal,
    getSupplierCallNotesHistory,
    getSupplierCallProspectStatus,
    getSupplierContacts,
    getSupplierConsumerDistanceFilterOptions,
    getSupplierConsumerDistances,
    getSupplierDashboardStats,
    getSupplierInStockItems,
    getSupplierLinkedDispatchRecords,
    getSupplierPortalDispatchRecords,
    getSupplierOtherProspectInformation,
    getSupplierTargetPricingProgressRail,
    getSupplierYardCapabilities,
    updateSupplierTargetPricingProgressRail,
    listDeadFreight,
    listDispatchStatuses,
    listDispatchStatusFilters,
    listLastCallResults,
    listMaterialTypes,
    listPaymentTerms,
    listPreparations,
    listSuppliers,
    listSupplierObjections,
    listTruckTypes,
    listUnitsOfMeasure,
    type ConsumerDistancesParams,
    type RadiusBasis,
    type DropdownOption,
    getDealFormOptions,
    listSupplierDeals,
    submitDeal,
    listDeals,
    type SubmitDealRequest,
    type DealListParams,
    type SupplierDealListParams,
    type SupplierTargetPricingProgressRailInput,
} from '../lib/supplier-api'

/* -------------------------------------------------------------------------- */
/*  Query keys                                                                 */
/* -------------------------------------------------------------------------- */

export const supplierKeys = {
    list: (search: string, skip: number, top: number) =>
        ['suppliers', 'list', search, skip, top] as const,
    detail: (recordId: number) => ['suppliers', 'detail', recordId] as const,
    portalDetail: (recordId: number) => ['suppliers', 'portal', recordId] as const,
    callProspectStatus: (recordId: number) =>
        ['suppliers', 'detail', recordId, 'call-prospect-status'] as const,
    yardCapabilities: (recordId: number) =>
        ['suppliers', 'detail', recordId, 'yard-capabilities'] as const,
    targetPricing: (recordId: number) =>
        ['suppliers', 'detail', recordId, 'target-pricing-progress-rail'] as const,
    contacts: (recordId: number) => ['suppliers', 'detail', recordId, 'contacts'] as const,
    inStockItems: (recordId: number) =>
        ['suppliers', 'detail', recordId, 'in-stock-items'] as const,
    callNotesHistory: (recordId: number) =>
        ['suppliers', 'detail', recordId, 'call-notes-history'] as const,
    dispatchRecords: (recordId: number, statuses?: readonly string[]) =>
        ['suppliers', 'detail', recordId, 'linked-its-dispatch-records', statuses ?? null] as const,
    portalDispatchRecords: (recordId: number, statuses?: readonly string[]) =>
        ['suppliers', 'portal', recordId, 'linked-its-dispatch-records', statuses ?? null] as const,
    dashboardStats: (recordId: number, statuses?: readonly string[]) =>
        ['suppliers', 'detail', recordId, 'dashboard-stats', statuses ?? null] as const,
    otherProspectInformation: (recordId: number) =>
        ['suppliers', 'detail', recordId, 'other-prospect-information'] as const,
    consumerDistances: (recordId: number, params: ConsumerDistancesParams) =>
        ['suppliers', 'detail', recordId, 'consumer-distances', params] as const,
    consumerDistanceFilterOptions: (recordId: number, radius?: number, radiusBasis?: string) =>
        ['suppliers', 'detail', recordId, 'consumer-distances', 'filter-options', radius ?? null, radiusBasis ?? null] as const,
    catalogs: ['suppliers', 'catalogs'] as const,
    statusFilters: ['suppliers', 'status-filters'] as const,
    dealFormOptions: ['suppliers', 'deals', 'form-options'] as const,
    deals: (params: DealListParams) => ['suppliers', 'deals', 'list', params] as const,
    supplierDeals: (recordId: number) => ['suppliers', 'detail', recordId, 'deal-opportunities'] as const,
}

/* -------------------------------------------------------------------------- */
/*  Queries                                                                    */
/* -------------------------------------------------------------------------- */

/** A page of the caller's suppliers, optionally filtered by name. */
export function useSuppliers(search: string, skip: number, top: number, enabled = true) {
    return useQuery({
        queryKey: supplierKeys.list(search, skip, top),
        queryFn: () => listSuppliers(search || undefined, skip, top),
        placeholderData: (previous) => previous,
        enabled,
    })
}

/** One supplier's details (404 when it isn't in the caller's scope). */
export function useSupplier(recordId: number) {
    return useQuery({
        queryKey: supplierKeys.detail(recordId),
        queryFn: () => getSupplier(recordId),
        enabled: recordId > 0,
    })
}

/** The allowlisted supplier profile for a linked-supplier portal. */
export function useSupplierPortal(recordId: number) {
    return useQuery({
        queryKey: supplierKeys.portalDetail(recordId),
        queryFn: () => getSupplierPortal(recordId),
        enabled: recordId > 0,
    })
}

/** One supplier's call and prospect status. */
export function useSupplierCallProspectStatus(recordId: number) {
    return useQuery({
        queryKey: supplierKeys.callProspectStatus(recordId),
        queryFn: () => getSupplierCallProspectStatus(recordId),
        enabled: recordId > 0,
    })
}

/** One supplier's yard capabilities. */
export function useSupplierYardCapabilities(recordId: number) {
    return useQuery({
        queryKey: supplierKeys.yardCapabilities(recordId),
        queryFn: () => getSupplierYardCapabilities(recordId),
        enabled: recordId > 0,
    })
}

/** One supplier's Target Pricing — Progress Rail. */
export function useSupplierTargetPricing(recordId: number) {
    return useQuery({
        queryKey: supplierKeys.targetPricing(recordId),
        queryFn: () => getSupplierTargetPricingProgressRail(recordId),
        enabled: recordId > 0,
    })
}

/** One supplier's contacts, main contact first. */
export function useSupplierContacts(recordId: number) {
    return useQuery({
        queryKey: supplierKeys.contacts(recordId),
        queryFn: () => getSupplierContacts(recordId),
        enabled: recordId > 0,
    })
}

/** One supplier's in-stock items. */
export function useSupplierInStockItems(recordId: number) {
    return useQuery({
        queryKey: supplierKeys.inStockItems(recordId),
        queryFn: () => getSupplierInStockItems(recordId),
        enabled: recordId > 0,
    })
}

/** One supplier's call notes history, newest first. */
export function useSupplierCallNotesHistory(recordId: number) {
    return useQuery({
        queryKey: supplierKeys.callNotesHistory(recordId),
        queryFn: () => getSupplierCallNotesHistory(recordId),
        enabled: recordId > 0,
    })
}

/** One supplier's linked ITS dispatch records, newest ship date first. */
export function useSupplierLinkedDispatchRecords(recordId: number, statuses?: readonly string[]) {
    return useQuery({
        queryKey: supplierKeys.dispatchRecords(recordId, statuses),
        queryFn: () => getSupplierLinkedDispatchRecords(recordId, statuses),
        enabled: recordId > 0,
    })
}

/** A supplier's portal-safe load and payment history. */
export function useSupplierPortalLinkedDispatchRecords(recordId: number, statuses?: readonly string[]) {
    return useQuery({
        queryKey: supplierKeys.portalDispatchRecords(recordId, statuses),
        queryFn: () => getSupplierPortalDispatchRecords(recordId, statuses),
        enabled: recordId > 0,
    })
}

/**
 * One supplier's Dashboard stats, from its ITS dispatch loads. `statuses` picks which
 * load statuses are counted; omit it for the backend default (Delivered).
 */
export function useSupplierDashboardStats(recordId: number, statuses?: readonly string[]) {
    return useQuery({
        queryKey: supplierKeys.dashboardStats(recordId, statuses),
        queryFn: () => getSupplierDashboardStats(recordId, statuses),
        enabled: recordId > 0,
    })
}

/**
 * One supplier's Other Prospect Information (Documents & Other): lead source,
 * reassignment, office, out-of-business flag and most recent activity.
 */
export function useSupplierOtherProspectInformation(recordId: number) {
    return useQuery({
        queryKey: supplierKeys.otherProspectInformation(recordId),
        queryFn: () => getSupplierOtherProspectInformation(recordId),
        enabled: recordId > 0,
    })
}

/**
 * A supplier's consumers within a radius, filtered, searched, sorted and paged.
 */
export function useSupplierConsumerDistances(recordId: number, params: ConsumerDistancesParams = {}) {
    return useQuery({
        queryKey: supplierKeys.consumerDistances(recordId, params),
        queryFn: () => getSupplierConsumerDistances(recordId, params),
        enabled: recordId > 0,
        placeholderData: (previous) => previous,
    })
}

/**
 * Filter dropdown options and slider ranges for the Consumer Distances tab,
 * for the same radius as the list (shares cache with the list query).
 */
export function useSupplierConsumerDistanceFilterOptions(
    recordId: number,
    radius?: number,
    radiusBasis?: RadiusBasis
) {
    return useQuery({
        queryKey: supplierKeys.consumerDistanceFilterOptions(recordId, radius, radiusBasis),
        queryFn: () => getSupplierConsumerDistanceFilterOptions(recordId, radius, radiusBasis),
        enabled: recordId > 0,
        staleTime: 5 * 60 * 1000, // 5 minutes - shares cache with list query
    })
}

/**
 * The statuses offered in the portal's status filter (every one but the Test values).
 * Static, so cached for the session.
 */
export function useDispatchStatusFilters() {
    return useQuery({
        queryKey: supplierKeys.statusFilters,
        staleTime: Infinity,
        queryFn: listDispatchStatusFilters,
    })
}

/** The static dropdown catalogs, as `value -> label` maps. Static, so cached for the session. */
export interface SupplierCatalogs {
    paymentTerms: Record<string, string>
    deadFreight: Record<string, string>
    lastCallResults: Record<string, string>
    supplierObjections: Record<string, string>
    materialTypes: Record<string, string>
    unitsOfMeasure: Record<string, string>
    preparations: Record<string, string>
    truckTypes: Record<string, string>
    dispatchStatuses: Record<string, string>
}

function toLabelMap(options: DropdownOption[]): Record<string, string> {
    return Object.fromEntries(options.map((option) => [option.value, option.label]))
}

export function useSupplierCatalogs() {
    return useQuery({
        queryKey: supplierKeys.catalogs,
        staleTime: Infinity,
        queryFn: async (): Promise<SupplierCatalogs> => {
            const [
                paymentTerms,
                deadFreight,
                lastCallResults,
                supplierObjections,
                materialTypes,
                unitsOfMeasure,
                preparations,
                truckTypes,
                dispatchStatuses,
            ] = await Promise.all([
                listPaymentTerms(),
                listDeadFreight(),
                listLastCallResults(),
                listSupplierObjections(),
                listMaterialTypes(),
                listUnitsOfMeasure(),
                listPreparations(),
                listTruckTypes(),
                listDispatchStatuses(),
            ])
            return {
                paymentTerms: toLabelMap(paymentTerms),
                deadFreight: toLabelMap(deadFreight),
                lastCallResults: toLabelMap(lastCallResults),
                supplierObjections: toLabelMap(supplierObjections),
                materialTypes: toLabelMap(materialTypes),
                unitsOfMeasure: toLabelMap(unitsOfMeasure),
                preparations: toLabelMap(preparations),
                truckTypes: toLabelMap(truckTypes),
                dispatchStatuses: toLabelMap(dispatchStatuses),
            }
        },
    })
}

/** The label for a dropdown `value`, falling back to the raw value (or `—`). */
export function catalogLabel(
    catalog: SupplierCatalogs | undefined,
    key: keyof SupplierCatalogs,
    value: string | null | undefined
): string | null {
    if (value == null) return null
    return catalog?.[key]?.[value] ?? value
}

/* -------------------------------------------------------------------------- */
/*  Deal Opportunities                                                         */
/* -------------------------------------------------------------------------- */

/**
 * The form's dropdown options: codes and labels for material types, packagings, and units.
 * Static, so cached for the session.
 */
export function useDealFormOptions() {
    return useQuery({
        queryKey: supplierKeys.dealFormOptions,
        staleTime: Infinity,
        queryFn: getDealFormOptions,
    })
}

/**
 * Submit a deal for a supplier.
 * Uses a mutation so it can show loading state and handle errors properly.
 */
export function useSubmitDeal() {
    const queryClient = useQueryClient()

    return useMutation({
        mutationFn: ({ recordId, request, idempotencyKey }: {
            recordId: number
            request: SubmitDealRequest
            idempotencyKey?: string
        }) => submitDeal(recordId, request, idempotencyKey),
        onSuccess: (_response, { recordId }) => Promise.all([
            queryClient.invalidateQueries({ queryKey: supplierKeys.supplierDeals(recordId) }),
            queryClient.invalidateQueries({ queryKey: ['suppliers', 'deals', 'list'] }),
        ]),
    })
}

/** Update a supplier's Target Pricing — Progress Rail, then refresh its read query. */
export function useUpdateSupplierTargetPricingProgressRail() {
    const queryClient = useQueryClient()

    return useMutation({
        mutationFn: ({ recordId, request }: {
            recordId: number
            request: SupplierTargetPricingProgressRailInput
        }) => updateSupplierTargetPricingProgressRail(recordId, request),
        onSuccess: (_response, { recordId }) => Promise.all([
            queryClient.invalidateQueries({ queryKey: supplierKeys.targetPricing(recordId) }),
            queryClient.invalidateQueries({ queryKey: supplierKeys.detail(recordId) }),
        ]),
    })
}

/**
 * List deal opportunities across suppliers.
 * Supports filtering, sorting, and pagination.
 */
export function useDeals(params: DealListParams = {}, enabled = true) {
    return useQuery({
        queryKey: supplierKeys.deals(params),
        queryFn: () => listDeals(params),
        placeholderData: (previous) => previous,
        enabled,
    })
}

/** List the caller-visible opportunities for one supplier. */
export function useSupplierDeals(recordId: number, params: SupplierDealListParams = {}) {
    return useQuery({
        queryKey: [...supplierKeys.supplierDeals(recordId), params],
        queryFn: () => listSupplierDeals(recordId, params),
    })
}
