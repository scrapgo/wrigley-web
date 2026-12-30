import { useState } from 'react'
import {
    Building2,
    Calendar,
    CheckCircle2,
    DollarSign,
    LayoutDashboard,
    Loader2,
    MessageSquare,
    Phone,
    Plus,
    Truck,
    XCircle,
} from 'lucide-react'

import { Button } from '../ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '../ui/card'
import { Badge } from '../ui/badge'
import {
    useSupplierPortal,
    useSupplierDashboardStats,
    useSupplierPortalLinkedDispatchRecords,
    useDispatchStatusFilters,
    useDealFormOptions,
    useSubmitDeal,
} from '../../hooks/useSupplierQueries'
import type { DropdownOption, PaymentStatus, SubmitDealRequest } from '../../lib/supplier-api'
import type { SupplierTooltipKey } from '../../lib/supplier-tooltips'
import { adminErrorMessage } from '../../lib/admin-errors'
import { InfoTip } from '../ui/info-tip'
import { formatCurrency, formatDate } from '../../lib/supplier-format'

/** The supplier portal's top navigation tabs. */
const TABS = [
    { key: 'dashboard', label: 'Dashboard', icon: LayoutDashboard },
    { key: 'payments', label: 'Payments', icon: DollarSign },
    { key: 'load-history', label: 'Load History', icon: Truck },
    { key: 'submit-deal', label: 'Submit a Deal', icon: Plus },
    { key: 'request-pickup', label: 'Request Pickup', icon: Calendar },
    { key: 'messages', label: 'Messages', icon: MessageSquare },
] as const

export function SupplierDashboardPanel({ recordId }: { recordId: number }) {
    const [activeTab, setActiveTab] = useState<'dashboard' | 'payments' | 'load-history' | 'submit-deal' | 'request-pickup' | 'messages'>('dashboard')

    const { data: supplierData, isLoading: supplierLoading } = useSupplierPortal(recordId)
    const [statuses, setStatuses] = useState<string[]>([])
    // One unfiltered fetch; the status chips filter it client-side so we can
    // show only the statuses this supplier actually has loads in.
    const { data: dispatchData, isLoading: dispatchLoading } = useSupplierPortalLinkedDispatchRecords(recordId)
    // Totals always come from the shared payment summary (all Delivered loads).
    // The status filter only narrows the load tables below, so the total pay
    // amount can't change with the current selection.
    const { data: stats, isLoading: statsLoading, isError: statsError } = useSupplierDashboardStats(recordId)
    const { data: statusFilters } = useDispatchStatusFilters()
    const { data: formOptionsData, isLoading: optionsLoading } = useDealFormOptions()
    const submitDealMutation = useSubmitDeal()

    /** A stat card's value: "…" while loading, "—" when the stats couldn't load. */
    const statValue = (format: (loaded: NonNullable<typeof stats>) => string) =>
        statsLoading ? '…' : stats ? format(stats) : '—'
    const currentOffer = statValue((s) => formatCurrency(s.currentOffer))
    const offerHint = stats?.currentOfferSource === 'lastLoadBuyPrice' ? 'Based on last load' : null
    const pendingSubtitle = statsError
        ? "Couldn't load"
        : stats
            ? `${stats.pendingPaymentCount} ${stats.pendingPaymentCount === 1 ? 'load' : 'loads'}`
            : 'Loading…'

    const supplier = supplierData?.supplier
    const allLoads = dispatchData?.dispatchRecords ?? []
    const recentLoads =
        statuses.length === 0
            ? allLoads
            : allLoads.filter((load) => load.status != null && statuses.includes(load.status))
    // Only offer chips for statuses this supplier has loads in, so every chip
    // changes the tables below.
    const presentStatuses = new Set(
        allLoads.map((load) => load.status).filter((status): status is string => Boolean(status))
    )
    const statusOptions = (statusFilters ?? []).filter((option) => presentStatuses.has(option.value))
    const toggleStatus = (value: string) =>
        setStatuses((prev) =>
            prev.includes(value) ? prev.filter((status) => status !== value) : [...prev, value]
        )

    const [dealForm, setDealForm] = useState<{
        materialType: string
        materialTypeOther: string
        quantityText: string
        unit: string
        packaging: string
        readyToShipBy: string
        askingPriceText: string
        askingPriceUnit: string
        notes: string
    }>({
        materialType: '',
        materialTypeOther: '',
        quantityText: '',
        unit: '',
        packaging: '',
        readyToShipBy: '',
        askingPriceText: '',
        askingPriceUnit: '',
        notes: '',
    })
    const [dealSubmitSuccess, setDealSubmitSuccess] = useState(false)
    const [dealSubmitError, setDealSubmitError] = useState<string | null>(null)

    const materialTypes = formOptionsData?.materialTypes.filter((m) => m.available) ?? []
    const packagings = formOptionsData?.packagings.filter((p) => p.available) ?? []
    const units = formOptionsData?.units.filter((u) => u.available) ?? []

    const selectedMaterialType = materialTypes.find((m) => m.code === dealForm.materialType)
    const showOtherMaterial = Boolean(selectedMaterialType?.requiresOtherText)

    const handleDealChange = (field: string, value: string) => {
        setDealForm((prev) => ({ ...prev, [field]: value }))
    }

    const [pickupForm, setPickupForm] = useState({
        materialForPickup: '',
        truckTypeNeeded: '',
        preferredPickupDate: '',
        preferredTime: '',
        estimatedLoadWeight: '',
        numberOfTrucks: '',
        pickupAddress: '',
        specialInstructions: '',
    })
    const [pickupSubmitting, setPickupSubmitting] = useState(false)
    const [pickupSubmitSuccess, setPickupSubmitSuccess] = useState(false)

    const handleSubmitDeal = async (e: React.FormEvent) => {
        e.preventDefault()
        setDealSubmitError(null)
        setDealSubmitSuccess(false)

        const idempotencyKey = crypto.randomUUID()

        const request: SubmitDealRequest = {
            materialType: dealForm.materialType || undefined,
            materialTypeOther: dealForm.materialTypeOther || undefined,
            quantityText: dealForm.quantityText || undefined,
            unit: dealForm.unit || undefined,
            packaging: dealForm.packaging || undefined,
            readyToShipBy: dealForm.readyToShipBy || undefined,
            askingPriceText: dealForm.askingPriceText || undefined,
            askingPriceUnit: dealForm.askingPriceUnit || undefined,
            notes: dealForm.notes || undefined,
        }

        try {
            await submitDealMutation.mutateAsync({
                recordId,
                request,
                idempotencyKey,
            })
            setDealSubmitSuccess(true)
        } catch (error) {
            setDealSubmitError(adminErrorMessage(error))
        }
    }

    const onSubmitPickup = (e: React.FormEvent) => {
        e.preventDefault()
        setPickupSubmitting(true)
        // TODO: Submit to backend when pickup request endpoint exists
        // Currently no backend endpoint for pickup requests
        setTimeout(() => {
            setPickupSubmitting(false)
            setPickupSubmitSuccess(true)
        }, 1500)
    }

    if (supplierLoading || dispatchLoading) {
        return (
            <div className="space-y-4">
                <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
                    {[...Array(4)].map((_, i) => (
                        <Card key={i} className="animate-pulse">
                            <CardContent className="p-5">
                                <div className="flex items-center justify-between">
                                    <div className="space-y-2">
                                        <div className="h-4 w-24 bg-muted" />
                                        <div className="h-8 w-20 bg-muted" />
                                        <div className="h-4 w-28 bg-muted" />
                                    </div>
                                    <div className="h-9 w-9 rounded-full bg-muted" />
                                </div>
                            </CardContent>
                        </Card>
                    ))}
                </div>
            </div>
        )
    }

    if (!supplier) {
        return (
            <div className="flex min-h-screen items-center justify-center bg-steel-50 px-4">
                <div className="max-w-md rounded-xl border border-border bg-card p-8 text-center shadow-card">
                    <h2 className="text-lg font-bold text-ink-900">Supplier not found</h2>
                    <p className="mt-2 text-sm text-muted-foreground">
                        No supplier with record ID {recordId}.
                    </p>
                    <Button variant="outline" size="sm" asChild className="mt-6">
                        <a href="/suppliers">Back to suppliers</a>
                    </Button>
                </div>
            </div>
        )
    }

    return (
        <div className="space-y-4">
            {/* Navigation tabs */}
            <div className="flex gap-1 overflow-x-auto pb-2">
                {TABS.map((tab) => {
                    const Icon = tab.icon
                    const isActive = activeTab === tab.key
                    return (
                        <button
                            key={tab.key}
                            onClick={() => setActiveTab(tab.key)}
                            className={`
                                flex items-center gap-2 px-4 py-2.5 rounded-lg text-sm font-medium transition-colors
                                whitespace-nowrap shrink-0
                                ${isActive
                                    ? 'bg-brand-500 text-white shadow-sm'
                                    : 'text-brand-600/70 hover:bg-brand-50 hover:text-brand-600'
                                }
                            `}
                        >
                            <Icon className="h-4 w-4" />
                            {tab.label}
                        </button>
                    )
                })}
            </div>

            {/* Dashboard tab content */}
            {activeTab === 'dashboard' && (
                <>
                    {/* Stat cards */}
                    <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 md:grid-cols-3 lg:grid-cols-5">
                        <StatCard
                            title="Total Paid (YTD)"
                            tooltip="totalPaidYtd"
                            value={statValue((s) => formatCurrency(s.totalPaidYtd))}
                            subtitle={
                                statsError
                                    ? "Couldn't load"
                                    : stats
                                        ? `${stats.paidYtdCount} ${stats.paidYtdCount === 1 ? 'load' : 'loads'} settled`
                                        : 'Loading…'
                            }
                            icon={DollarSign}
                            tone="bg-brand-50 text-brand-700 border-brand-100"
                        />
                        <StatCard
                            title="Pending Payment"
                            tooltip="pendingPayment"
                            value={statValue((s) => formatCurrency(s.pendingPaymentAmount))}
                            subtitle={pendingSubtitle}
                            icon={Calendar}
                            tone="bg-amber-50 text-amber-700 border-amber-100"
                        />
                        <StatCard
                            title="Loads (Last 90 Days)"
                            tooltip="loadsLast90Days"
                            value={statValue((s) => String(s.loadsLast90Days))}
                            subtitle={
                                statsError
                                    ? "Couldn't load"
                                    : stats
                                        ? formatCurrency(stats.deliveredLast90DaysAmount)
                                        : 'Loading…'
                            }
                            icon={Truck}
                            tone="bg-muted/50 text-muted-foreground border-muted/20"
                        />
                        <StatCard
                            title="Loads (Before 90 Days)"
                            tooltip="deliveredBefore90Days"
                            value={statValue((s) => String(s.deliveredBefore90Days))}
                            subtitle={
                                statsError
                                    ? "Couldn't load"
                                    : stats
                                        ? formatCurrency(stats.deliveredBefore90DaysAmount)
                                        : 'Loading…'
                            }
                            icon={Truck}
                            tone="bg-muted/50 text-muted-foreground border-muted/20"
                        />
                        <StatCard
                            title="Current Offer"
                            tooltip="currentOffer"
                            value={currentOffer}
                            subtitle={offerHint ?? supplier.paymentTerms ?? 'Standard terms'}
                            icon={Building2}
                            tone="bg-brand-50 text-brand-700 border-brand-100"
                        />
                    </div>

                    <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
                        {/* Recent Loads */}
                        <Card className="lg:col-span-2">
                            <CardHeader className="flex flex-row items-center justify-between space-y-0">
                                <div>
                                    <CardTitle className="text-base font-semibold">Recent Loads</CardTitle>
                                </div>
                            </CardHeader>
                            <CardContent>
                                <StatusFilterRow options={statusOptions} selected={statuses} onToggle={toggleStatus} />
                                <div className="overflow-x-auto">
                                    <table className="w-full text-sm">
                                        <thead>
                                            <tr className="border-b border-border text-left text-xs font-semibold uppercase tracking-wide text-muted-foreground">
                                                <th className="px-6 py-3"><Hint field="loadNumber">Load #</Hint></th>
                                                <th className="px-6 py-3"><Hint field="material">Material</Hint></th>
                                                <th className="px-6 py-3"><Hint field="weight">Weight</Hint></th>
                                                <th className="px-6 py-3"><Hint field="shipDate">Ship Date</Hint></th>
                                                <th className="px-6 py-3"><Hint field="status">Status</Hint></th>
                                                <th className="px-6 py-3 text-right"><Hint field="consumer" align="end">Consumer</Hint></th>
                                            </tr>
                                        </thead>
                                        <tbody className="divide-y divide-border">
                                            {recentLoads.length === 0 ? (
                                                <tr>
                                                    <td colSpan={6} className="px-6 py-8 text-center text-muted-foreground">
                                                        No recent loads found.
                                                    </td>
                                                </tr>
                                            ) : (
                                                recentLoads.map((load) => (
                                                    <tr key={load.recordId} className="transition-colors hover:bg-muted/40">
                                                        <td className="px-6 py-3.5 font-mono text-xs text-muted-foreground">
                                                            #{load.loadNumber}
                                                        </td>
                                                        <td className="px-6 py-3.5 text-ink-700">{load.material ?? '—'}</td>
                                                        <td className="px-6 py-3.5 text-ink-700">
                                                            {load.weight != null ? `${load.weight} NT` : '—'}
                                                        </td>
                                                        <td className="px-6 py-3.5 text-ink-700">{load.shipDate ?? '—'}</td>
                                                        <td className="px-6 py-3.5">
                                                            <Badge variant="success">
                                                                {load.status ?? '—'}
                                                            </Badge>
                                                        </td>
                                                        <td className="px-6 py-3.5 text-right font-semibold text-ink-900">
                                                            {load.consumer ?? '—'}
                                                        </td>
                                                    </tr>
                                                ))
                                            )}
                                        </tbody>
                                    </table>
                                </div>
                            </CardContent>
                        </Card>

                        {/* Your ScrapGo Rep & Quick Actions */}
                        <Card>
                            <CardHeader className="flex flex-row items-center justify-between space-y-0">
                                <CardTitle className="text-base font-semibold">Your ScrapGo Rep</CardTitle>
                            </CardHeader>
                            <CardContent className="space-y-4">
                                <div className="flex items-center gap-3">
                                    <div className="flex h-10 w-10 items-center justify-center rounded-full bg-brand-100 text-brand-600 font-bold text-sm">
                                        {supplier.scrapGoRep?.name?.charAt(0) || 'J'}
                                    </div>
                                    <div className="min-w-0 flex-1">
                                        <p className="text-sm font-semibold text-ink-900">
                                            {supplier.scrapGoRep?.name || 'ScrapGo Rep'}
                                        </p>
                                        <p className="text-xs text-muted-foreground">
                                            {supplier.scrapGoRep?.email || '—'}
                                        </p>
                                    </div>
                                </div>
                                <div className="flex items-center gap-2">
                                    <Button variant="outline" size="sm" className="flex-1">
                                        <Phone className="h-3.5 w-3.5" />
                                        <span className="ml-1 text-xs">Call</span>
                                    </Button>
                                    <Button size="sm" className="flex-1 bg-brand-600 text-white">
                                        <MessageSquare className="h-3.5 w-3.5" />
                                        <span className="ml-1 text-xs">Message</span>
                                    </Button>
                                </div>

                                <div className="pt-4 border-t border-border">
                                    <CardTitle className="text-base font-semibold">Quick Actions</CardTitle>
                                    <div className="mt-2 space-y-2">
                                        <QuickActionButton icon={Plus} label="Submit a Deal Opportunity" />
                                        <QuickActionButton icon={Truck} label="Request Truck Pickup" />
                                        <QuickActionButton icon={Calendar} label="Check Load Weight" />
                                    </div>
                                </div>
                            </CardContent>
                        </Card>
                    </div>
                </>
            )}

            {/* Payments tab content */}
            {activeTab === 'payments' && (
                <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
                    <StatCard
                        title="Total Paid (YTD)"
                        tooltip="totalPaidYtd"
                        value={statValue((s) => formatCurrency(s.totalPaidYtd))}
                        subtitle={
                            statsError
                                ? "Couldn't load"
                                : stats
                                    ? `${stats.paidYtdCount} ${stats.paidYtdCount === 1 ? 'load' : 'loads'} settled`
                                    : 'Loading…'
                        }
                        icon={DollarSign}
                        tone="bg-brand-50 text-brand-700 border-brand-100"
                    />
                    <StatCard
                        title="Pending Payment"
                        tooltip="pendingPayment"
                        value={statValue((s) => formatCurrency(s.pendingPaymentAmount))}
                        subtitle={pendingSubtitle}
                        icon={Calendar}
                        tone="bg-amber-50 text-amber-700 border-amber-100"
                    />
                    <StatCard
                        title="Last Payment"
                        tooltip="lastDeliveredDate"
                        value={statValue((s) => formatDate(s.lastDeliveredDate) ?? '—')}
                        subtitle={
                            statsError
                                ? "Couldn't load"
                                : stats?.lastLoadNumber
                                    ? `Load #${stats.lastLoadNumber}`
                                    : 'No delivered loads'
                        }
                        icon={Truck}
                        tone="bg-brand-50 text-brand-700 border-brand-100"
                    />
                    <StatCard
                        title="Payment Terms"
                        tooltip="paymentTerms"
                        value={supplier.paymentTerms ?? '—'}
                        subtitle={
                            statsError
                                ? "Couldn't load"
                                : stats
                                    ? `As of ${formatDate(stats.asOf) ?? stats.asOf}`
                                    : 'Loading…'
                        }
                        icon={Building2}
                        tone="bg-brand-50 text-brand-700 border-brand-100"
                    />
                </div>
            )}

            {/* Payment History table */}
            {activeTab === 'payments' && (
                <Card>
                    <CardHeader className="flex flex-row items-center justify-between space-y-0">
                        <div>
                            <CardTitle className="text-base font-semibold">Payment History</CardTitle>
                        </div>
                    </CardHeader>
                    <CardContent>
                        <StatusFilterRow options={statusOptions} selected={statuses} onToggle={toggleStatus} />
                        <div className="overflow-x-auto">
                            <table className="w-full text-sm">
                                <thead>
                                    <tr className="border-b border-border text-left text-xs font-semibold uppercase tracking-wide text-muted-foreground">
                                        <th className="px-6 py-3"><Hint field="loadNumber">Load #</Hint></th>
                                        <th className="px-6 py-3"><Hint field="material">Material</Hint></th>
                                        <th className="px-6 py-3"><Hint field="weight">Weight</Hint></th>
                                        <th className="px-6 py-3"><Hint field="shipDate">Ship Date</Hint></th>
                                        <th className="px-6 py-3"><Hint field="deliveryDate">Delivery Date</Hint></th>
                                        <th className="px-6 py-3"><Hint field="status">Status</Hint></th>
                                        <th className="px-6 py-3"><Hint field="paymentStatus">Payment Status</Hint></th>
                                        <th className="px-6 py-3 text-right"><Hint field="paymentAmount" align="end">Amount Paid</Hint></th>
                                        <th className="px-6 py-3 text-right"><Hint field="paymentDate" align="end">Payment Date</Hint></th>
                                    </tr>
                                </thead>
                                <tbody className="divide-y divide-border">
                                    {recentLoads.length === 0 ? (
                                        <tr>
                                            <td colSpan={9} className="px-6 py-8 text-center text-muted-foreground">
                                                No payment history found.
                                            </td>
                                        </tr>
                                    ) : (
                                        recentLoads.map((load) => (
                                            <tr key={load.recordId} className="transition-colors hover:bg-muted/40">
                                                <td className="px-6 py-3.5 font-mono text-xs text-muted-foreground">
                                                    #{load.loadNumber}
                                                </td>
                                                <td className="px-6 py-3.5 text-ink-700">{load.material ?? '—'}</td>
                                                <td className="px-6 py-3.5 text-ink-700">
                                                    {load.weight != null ? `${load.weight} NT` : '—'}
                                                </td>
                                                <td className="px-6 py-3.5 text-ink-700">
                                                    {formatDate(load.shipDate) ?? '—'}
                                                </td>
                                                <td className="px-6 py-3.5 text-ink-700">
                                                    {formatDate(load.deliveryDate) ?? '—'}
                                                </td>
                                                <td className="px-6 py-3.5">
                                                    <Badge variant="success">
                                                        {load.status ?? '—'}
                                                    </Badge>
                                                </td>
                                                <td className="px-6 py-3.5">
                                                    <PaymentStatusBadge status={load.paymentStatus} />
                                                </td>
                                                <td className="px-6 py-3.5 text-right font-semibold text-ink-900">
                                                    {formatCurrency(load.paymentAmount)}
                                                </td>
                                                <td className="px-6 py-3.5 text-right text-xs text-muted-foreground">
                                                    {formatDate(load.paymentDate) ?? '—'}
                                                </td>
                                            </tr>
                                        ))
                                    )}
                                </tbody>
                            </table>
                        </div>
                    </CardContent>
                </Card>
            )}

            {/* Load History tab content */}
            {activeTab === 'load-history' && (
                <Card>
                    <CardHeader className="flex flex-row items-center justify-between space-y-0">
                        <div>
                            <CardTitle className="text-base font-semibold">Load History</CardTitle>
                            <p className="mt-1 text-xs text-muted-foreground">
                                All loads delivered by {supplier.account || 'this supplier'}.
                            </p>
                        </div>
                    </CardHeader>
                    <CardContent>
                        <StatusFilterRow options={statusOptions} selected={statuses} onToggle={toggleStatus} />
                        <div className="overflow-x-auto">
                            <table className="w-full text-sm">
                                <thead>
                                    <tr className="border-b border-border text-left text-xs font-semibold uppercase tracking-wide text-muted-foreground">
                                        <th className="px-6 py-3"><Hint field="loadNumber">Load #</Hint></th>
                                        <th className="px-6 py-3"><Hint field="material">Material</Hint></th>
                                        <th className="px-6 py-3"><Hint field="weight">Weight</Hint></th>
                                        <th className="px-6 py-3"><Hint field="shipDate">Ship Date</Hint></th>
                                        <th className="px-6 py-3"><Hint field="deliveryDate">Delivery Date</Hint></th>
                                        <th className="px-6 py-3"><Hint field="status">Status</Hint></th>
                                        <th className="px-6 py-3"><Hint field="scaleTicketNumber">Scale Ticket #</Hint></th>
                                        <th className="px-6 py-3"><Hint field="equipmentType">Equipment Type</Hint></th>
                                        <th className="px-6 py-3"><Hint field="shipperPoNumbers">Shipper PO #s</Hint></th>
                                        <th className="px-6 py-3 text-right"><Hint field="consumer" align="end">Consumer</Hint></th>
                                    </tr>
                                </thead>
                                <tbody className="divide-y divide-border">
                                    {recentLoads.length === 0 ? (
                                        <tr>
                                            <td colSpan={10} className="px-6 py-8 text-center text-muted-foreground">
                                                No load history found.
                                            </td>
                                        </tr>
                                    ) : (
                                        recentLoads.map((load) => (
                                            <tr key={load.recordId} className="transition-colors hover:bg-muted/40">
                                                <td className="px-6 py-3.5 font-mono text-xs text-muted-foreground">
                                                    #{load.loadNumber}
                                                </td>
                                                <td className="px-6 py-3.5 text-ink-700">{load.material ?? '—'}</td>
                                                <td className="px-6 py-3.5 text-ink-700">
                                                    {load.weight != null ? `${load.weight} NT` : '—'}
                                                </td>
                                                <td className="px-6 py-3.5 text-ink-700">
                                                    {formatDate(load.shipDate) ?? '—'}
                                                </td>
                                                <td className="px-6 py-3.5 text-ink-700">
                                                    {formatDate(load.deliveryDate) ?? '—'}
                                                </td>
                                                <td className="px-6 py-3.5">
                                                    <Badge variant="success">
                                                        {load.status ?? '—'}
                                                    </Badge>
                                                </td>
                                                <td className="px-6 py-3.5 text-ink-700">
                                                    {load.scaleTicketNumber ?? '—'}
                                                </td>
                                                <td className="px-6 py-3.5 text-ink-700">
                                                    {load.equipmentType ?? '—'}
                                                </td>
                                                <td className="px-6 py-3.5 text-ink-700">
                                                    {load.shipperPoNumbers ?? '—'}
                                                </td>
                                                <td className="px-6 py-3.5 text-ink-700">
                                                    {load.consumer ?? '—'}
                                                </td>
                                            </tr>
                                        ))
                                    )}
                                </tbody>
                            </table>
                        </div>
                    </CardContent>
                </Card>
            )}

            {/* Submit a Deal tab content */}
            {activeTab === 'submit-deal' && (
                <Card>
                    <CardHeader className="flex flex-row items-center justify-between space-y-0">
                        <div>
                            <CardTitle className="text-base font-semibold">Submit a Deal Opportunity</CardTitle>
                            <p className="mt-1 text-xs text-muted-foreground">
                                Have material ready to move? Submit the details and we'll give you a competitive offer fast.
                            </p>
                        </div>
                    </CardHeader>
                    <CardContent>
                        {optionsLoading ? (
                            <div className="flex items-center justify-center py-8">
                                <Loader2 className="h-6 w-6 animate-spin text-muted-foreground" />
                                <span className="ml-2 text-sm text-muted-foreground">Loading deal options…</span>
                            </div>
                        ) : (
                            <form onSubmit={handleSubmitDeal} className="space-y-4">
                                <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
                                    <div className="space-y-2">
                                        <label className="text-xs font-medium text-muted-foreground uppercase tracking-wide">
                                            Material Type
                                        </label>
                                        <select
                                            value={dealForm.materialType}
                                            onChange={(e) => handleDealChange('materialType', e.target.value)}
                                            className="h-10 w-full rounded-lg border border-input bg-background px-3 py-2 text-sm text-ink-900 focus:ring-2 focus:ring-brand-500"
                                        >
                                            <option value="">Select material type</option>
                                            {materialTypes.map((m) => (
                                                <option key={m.code} value={m.code} disabled={!m.available}>
                                                    {m.label} {!m.available && ' (unavailable)'}
                                                </option>
                                            ))}
                                        </select>
                                        {showOtherMaterial && (
                                            <div className="space-y-1 mt-2">
                                                <label className="text-xs font-medium text-muted-foreground uppercase tracking-wide">
                                                    Material Description
                                                </label>
                                                <input
                                                    type="text"
                                                    value={dealForm.materialTypeOther}
                                                    onChange={(e) => handleDealChange('materialTypeOther', e.target.value)}
                                                    placeholder="Describe the material (e.g., 'Cast Iron Engine Blocks')"
                                                    className="h-10 w-full rounded-lg border border-input bg-background px-3 py-2 text-sm text-ink-900 focus:ring-2 focus:ring-brand-500"
                                                />
                                                <p className="text-xs text-muted-foreground">
                                                    Required when selecting "Other" as the material type.
                                                </p>
                                            </div>
                                        )}
                                    </div>
                                    <div className="space-y-2">
                                        <label className="text-xs font-medium text-muted-foreground uppercase tracking-wide">
                                            Quantity
                                        </label>
                                        <input
                                            type="text"
                                            value={dealForm.quantityText}
                                            onChange={(e) => handleDealChange('quantityText', e.target.value)}
                                            placeholder="e.g. 20 NT or 40,000 lbs"
                                            className="h-10 w-full rounded-lg border border-input bg-background px-3 py-2 text-sm text-ink-900 focus:ring-2 focus:ring-brand-500"
                                        />
                                    </div>
                                    <div className="space-y-2">
                                        <label className="text-xs font-medium text-muted-foreground uppercase tracking-wide">
                                            Unit
                                        </label>
                                        <select
                                            value={dealForm.unit}
                                            onChange={(e) => handleDealChange('unit', e.target.value)}
                                            className="h-10 w-full rounded-lg border border-input bg-background px-3 py-2 text-sm text-ink-900 focus:ring-2 focus:ring-brand-500"
                                        >
                                            <option value="">Auto-detected from quantity</option>
                                            {units.map((u) => (
                                                <option key={u.code} value={u.code} disabled={!u.available}>
                                                    {u.label}
                                                </option>
                                            ))}
                                        </select>
                                        <p className="text-xs text-muted-foreground">
                                            Optional: will be auto-detected from quantity text.
                                        </p>
                                    </div>
                                    <div className="space-y-2">
                                        <label className="text-xs font-medium text-muted-foreground uppercase tracking-wide">
                                            Packaging
                                        </label>
                                        <select
                                            value={dealForm.packaging}
                                            onChange={(e) => handleDealChange('packaging', e.target.value)}
                                            className="h-10 w-full rounded-lg border border-input bg-background px-3 py-2 text-sm text-ink-900 focus:ring-2 focus:ring-brand-500"
                                        >
                                            <option value="">Select packaging</option>
                                            {packagings.map((p) => (
                                                <option key={p.code} value={p.code} disabled={!p.available}>
                                                    {p.label} {!p.available && ' (unavailable)'}
                                                </option>
                                            ))}
                                        </select>
                                    </div>
                                    <div className="space-y-2">
                                        <label className="text-xs font-medium text-muted-foreground uppercase tracking-wide">
                                            Ready to Ship By
                                        </label>
                                        <input
                                            type="date"
                                            value={dealForm.readyToShipBy}
                                            onChange={(e) => handleDealChange('readyToShipBy', e.target.value)}
                                            min={new Date().toISOString().split('T')[0]}
                                            className="h-10 w-full rounded-lg border border-input bg-background px-3 py-2 text-sm text-ink-900 focus:ring-2 focus:ring-brand-500"
                                        />
                                    </div>
                                </div>
                                <div className="space-y-2">
                                    <label className="text-xs font-medium text-muted-foreground uppercase tracking-wide">
                                        Your Asking Price (Optional)
                                    </label>
                                    <div className="flex items-end gap-2">
                                        <input
                                            type="text"
                                            value={dealForm.askingPriceText}
                                            onChange={(e) => handleDealChange('askingPriceText', e.target.value)}
                                            placeholder="e.g. $195/NT"
                                            className="flex-1 h-10 rounded-lg border border-input bg-background px-3 py-2 text-sm text-ink-900 focus:ring-2 focus:ring-brand-500"
                                        />
                                        <select
                                            value={dealForm.askingPriceUnit}
                                            onChange={(e) => handleDealChange('askingPriceUnit', e.target.value)}
                                            className="h-10 w-32 rounded-lg border border-input bg-background px-3 py-2 text-sm text-ink-900 focus:ring-2 focus:ring-brand-500"
                                        >
                                            <option value="">Auto-detected</option>
                                            {units.map((u) => (
                                                <option key={u.code} value={u.code} disabled={!u.available}>
                                                    {u.label}
                                                </option>
                                            ))}
                                        </select>
                                    </div>
                                    <p className="text-xs text-muted-foreground">
                                        Optional: enter price with unit (e.g., "$195/NT").
                                    </p>
                                </div>
                                <div className="space-y-2">
                                    <label className="text-xs font-medium text-muted-foreground uppercase tracking-wide">
                                        Additional Notes
                                    </label>
                                    <textarea
                                        value={dealForm.notes}
                                        onChange={(e) => handleDealChange('notes', e.target.value)}
                                        placeholder="Condition, access details, any special handling requirements..."
                                        rows={3}
                                        className="w-full rounded-lg border border-input bg-background px-3 py-2 text-sm text-ink-900 focus:ring-2 focus:ring-brand-500"
                                    />
                                </div>
                                <Button
                                    type="submit"
                                    disabled={submitDealMutation.isPending}
                                    className="w-full bg-brand-600 text-white hover:bg-brand-500 disabled:bg-brand-600/50"
                                >
                                    {submitDealMutation.isPending ? (
                                        <>
                                            <Loader2 className="h-4 w-4 animate-spin mr-2" />
                                            Submitting…
                                        </>
                                    ) : (
                                        'Submit Deal Opportunity'
                                    )}
                                </Button>
                                {dealSubmitSuccess && (
                                    <div className="mt-4 p-3 rounded-lg bg-brand-50 border border-brand-100">
                                        <div className="flex items-start gap-2">
                                            <CheckCircle2 className="h-4 w-4 text-brand-600 mt-0.5" />
                                            <div>
                                                <p className="text-sm font-medium text-brand-800">Deal opportunity submitted</p>
                                                <p className="text-xs text-brand-600">
                                                    Our team will review your submission and get back to you with a competitive offer.
                                                </p>
                                            </div>
                                        </div>
                                    </div>
                                )}
                                {dealSubmitError && (
                                    <div className="mt-4 p-3 rounded-lg bg-red-50 border border-red-100">
                                        <div className="flex items-start gap-2">
                                            <XCircle className="h-4 w-4 text-red-600 mt-0.5" />
                                            <div>
                                                <p className="text-sm font-medium text-red-800">Failed to submit deal</p>
                                                <p className="text-xs text-red-600">{dealSubmitError}</p>
                                            </div>
                                        </div>
                                    </div>
                                )}
                            </form>
                        )}
                    </CardContent>
                </Card>
            )}

            {/* Request Pickup tab content */}
            {activeTab === 'request-pickup' && (
                <Card>
                    <CardHeader className="flex flex-row items-center justify-between space-y-0">
                        <div>
                            <CardTitle className="text-base font-semibold">Request Truck Pickup</CardTitle>
                            <p className="mt-1 text-xs text-muted-foreground">
                                Request a truck and we'll dispatch a driver to your yard. A rep will confirm availability within 24 hours.
                            </p>
                        </div>
                    </CardHeader>
                    <CardContent>
                        <form onSubmit={onSubmitPickup} className="space-y-4">
                            <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
                                <div className="space-y-2">
                                    <label className="text-xs font-medium text-muted-foreground uppercase tracking-wide">
                                        Material for Pickup
                                    </label>
                                    <select
                                        value={pickupForm.materialForPickup}
                                        onChange={(e) => setPickupForm((prev) => ({ ...prev, materialForPickup: e.target.value }))}
                                        className="h-10 w-full rounded-lg border border-input bg-background px-3 py-2 text-sm text-ink-900 focus:ring-2 focus:ring-brand-500"
                                    >
                                        <option value="">Select material</option>
                                        <option value="Crushed Cars w/o Motors">Crushed Cars w/o Motors</option>
                                        <option value="HMS 80:20">HMS 80:20</option>
                                        <option value="Aluminum Wheels">Aluminum Wheels</option>
                                        <option value="Copper #2">Copper #2</option>
                                        <option value="Yellow Brass">Yellow Brass</option>
                                        <option value="Shredded">Shredded</option>
                                    </select>
                                </div>
                                <div className="space-y-2">
                                    <label className="text-xs font-medium text-muted-foreground uppercase tracking-wide">
                                        Truck Type Needed
                                    </label>
                                    <select
                                        value={pickupForm.truckTypeNeeded}
                                        onChange={(e) => setPickupForm((prev) => ({ ...prev, truckTypeNeeded: e.target.value }))}
                                        className="h-10 w-full rounded-lg border border-input bg-background px-3 py-2 text-sm text-ink-900 focus:ring-2 focus:ring-brand-500"
                                    >
                                        <option value="">Select truck type</option>
                                        <option value="Flatbed Trailer">Flatbed Trailer</option>
                                        <option value="Van Trailer">Van Trailer</option>
                                        <option value="Dump Trailer">Dump Trailer</option>
                                        <option value="Roll-Off">Roll-Off</option>
                                    </select>
                                </div>
                                <div className="space-y-2">
                                    <label className="text-xs font-medium text-muted-foreground uppercase tracking-wide">
                                        Preferred Pickup Date
                                    </label>
                                    <input
                                        type="date"
                                        value={pickupForm.preferredPickupDate}
                                        onChange={(e) => setPickupForm((prev) => ({ ...prev, preferredPickupDate: e.target.value }))}
                                        className="h-10 w-full rounded-lg border border-input bg-background px-3 py-2 text-sm text-ink-900 focus:ring-2 focus:ring-brand-500"
                                    />
                                </div>
                                <div className="space-y-2">
                                    <label className="text-xs font-medium text-muted-foreground uppercase tracking-wide">
                                        Preferred Time
                                    </label>
                                    <select
                                        value={pickupForm.preferredTime}
                                        onChange={(e) => setPickupForm((prev) => ({ ...prev, preferredTime: e.target.value }))}
                                        className="h-10 w-full rounded-lg border border-input bg-background px-3 py-2 text-sm text-ink-900 focus:ring-2 focus:ring-brand-500"
                                    >
                                        <option value="">Select time window</option>
                                        <option value="Morning (7am-12pm)">Morning (7am-12pm)</option>
                                        <option value="Afternoon (12pm-5pm)">Afternoon (12pm-5pm)</option>
                                        <option value="Anytime">Anytime</option>
                                    </select>
                                </div>
                                <div className="space-y-2">
                                    <label className="text-xs font-medium text-muted-foreground uppercase tracking-wide">
                                        Estimated Load Weight
                                    </label>
                                    <input
                                        type="text"
                                        value={pickupForm.estimatedLoadWeight}
                                        onChange={(e) => setPickupForm((prev) => ({ ...prev, estimatedLoadWeight: e.target.value }))}
                                        placeholder="e.g. 20 NT"
                                        className="h-10 w-full rounded-lg border border-input bg-background px-3 py-2 text-sm text-ink-900 focus:ring-2 focus:ring-brand-500"
                                    />
                                </div>
                                <div className="space-y-2">
                                    <label className="text-xs font-medium text-muted-foreground uppercase tracking-wide">
                                        Number of Trucks
                                    </label>
                                    <input
                                        type="number"
                                        min="1"
                                        value={pickupForm.numberOfTrucks}
                                        onChange={(e) => setPickupForm((prev) => ({ ...prev, numberOfTrucks: e.target.value }))}
                                        placeholder="1"
                                        className="h-10 w-full rounded-lg border border-input bg-background px-3 py-2 text-sm text-ink-900 focus:ring-2 focus:ring-brand-500"
                                    />
                                </div>
                            </div>
                            <div className="space-y-2">
                                <label className="text-xs font-medium text-muted-foreground uppercase tracking-wide">
                                    Pickup Address
                                </label>
                                <input
                                    type="text"
                                    value={pickupForm.pickupAddress}
                                    onChange={(e) => setPickupForm((prev) => ({ ...prev, pickupAddress: e.target.value }))}
                                    placeholder="Street address, city, state, ZIP"
                                    className="h-10 w-full rounded-lg border border-input bg-background px-3 py-2 text-sm text-ink-900 focus:ring-2 focus:ring-brand-500"
                                />
                            </div>
                            <div className="space-y-2">
                                <label className="text-xs font-medium text-muted-foreground uppercase tracking-wide">
                                    Special Instructions
                                </label>
                                <textarea
                                    value={pickupForm.specialInstructions}
                                    onChange={(e) => setPickupForm((prev) => ({ ...prev, specialInstructions: e.target.value }))}
                                    placeholder="Gate codes, loading dock access, contact on site..."
                                    rows={3}
                                    className="w-full rounded-lg border border-input bg-background px-3 py-2 text-sm text-ink-900 focus:ring-2 focus:ring-brand-500"
                                />
                            </div>
                            <Button
                                type="submit"
                                disabled={pickupSubmitting}
                                className="w-full bg-brand-600 text-white hover:bg-brand-500 disabled:bg-brand-600/50"
                            >
                                {pickupSubmitting ? 'Submitting...' : 'Submit Pickup Request'}
                            </Button>
                            {pickupSubmitSuccess && (
                                <div className="mt-4 p-3 rounded-lg bg-brand-50 border border-brand-100">
                                    <div className="flex items-start gap-2">
                                        <CheckCircle2 className="h-4 w-4 text-brand-600 mt-0.5" />
                                        <div>
                                            <p className="text-sm font-medium text-brand-800">Pickup request submitted</p>
                                            <p className="text-xs text-brand-600">
                                                A rep will confirm availability within 24 hours.
                                            </p>
                                        </div>
                                    </div>
                                </div>
                            )}
                        </form>
                    </CardContent>
                </Card>
            )}

            {/* Messages tab content */}
            {activeTab === 'messages' && (
                <Card>
                    <CardHeader className="flex flex-row items-center justify-between space-y-0">
                        <div>
                            <CardTitle className="text-base font-semibold">Messages</CardTitle>
                            <p className="mt-1 text-xs text-muted-foreground">
                                Coming soon — direct messaging with your ScrapGo team.
                            </p>
                        </div>
                    </CardHeader>
                    <CardContent className="flex flex-col h-[500px] items-center justify-center">
                        <div className="text-center">
                            <MessageSquare className="h-12 w-12 text-muted-foreground mx-auto mb-4" />
                            <h3 className="text-lg font-semibold text-ink-900">Messages coming soon</h3>
                            <p className="text-sm text-muted-foreground mt-1">
                                Direct messaging with your ScrapGo team will be available in a future update.
                            </p>
                        </div>
                    </CardContent>
                </Card>
            )}
        </div>
    )
}

/** The badge color for each derived payment status. */
const PAYMENT_STATUS_VARIANT: Record<PaymentStatus, 'success' | 'warning' | 'neutral' | 'outline'> = {
    Paid: 'success',
    Scheduled: 'warning',
    Unscheduled: 'neutral',
    NotApplicable: 'outline',
}

/**
 * A load's derived payment status. The backend computes it from the load's status and
 * Payment Date, so an absent value means the load couldn't be classified — shown as "—".
 */
function PaymentStatusBadge({ status }: { status: PaymentStatus | null }) {
    if (!status) return <span className="text-xs text-muted-foreground">—</span>

    return <Badge variant={PAYMENT_STATUS_VARIANT[status]}>{status}</Badge>
}

/** Status filter pills, shown only above a table they actually filter. */
function StatusFilterRow({
    options,
    selected,
    onToggle,
}: {
    options: DropdownOption[]
    selected: string[]
    onToggle: (value: string) => void
}) {
    if (options.length === 0) return null
    return (
        <div className="flex flex-wrap items-center gap-2 pb-3">
            <span className="inline-flex items-center gap-1 text-xs font-medium text-muted-foreground uppercase tracking-wide">
                Filter by status
                <InfoTip text="Filters the loads below. Summary totals always use all Delivered loads, so the total pay amount does not change with this filter." align="start" />
            </span>
            <div className="flex flex-wrap gap-2">
                {options.map((option) => {
                    const isSelected = selected.includes(option.value)
                    return (
                        <Button
                            key={option.value}
                            variant={isSelected ? 'default' : 'outline'}
                            size="sm"
                            onClick={() => onToggle(option.value)}
                        >
                            {option.label}
                        </Button>
                    )
                })}
            </div>
        </div>
    )
}

function StatCard({
    title,
    value,
    subtitle,
    icon: Icon,
    tone,
    tooltip,
}: {
    title: string
    value: string
    subtitle: string
    icon: React.ComponentType<{ className?: string }>
    tone: string
    tooltip?: SupplierTooltipKey
}) {
    return (
        <Card className={tone}>
            <CardContent className="p-5">
                <div className="flex items-center justify-between">
                    <div>
                        <div className="flex items-center gap-1">
                            <p className="text-xs font-medium text-muted-foreground">{title}</p>
                            {tooltip && <InfoTip field={tooltip} align="start" />}
                        </div>
                        <p className="mt-1 text-2xl font-bold text-ink-900">{value}</p>
                        <p className="mt-0.5 text-xs text-muted-foreground">{subtitle}</p>
                    </div>
                    <div className="flex h-9 w-9 items-center justify-center rounded-lg bg-white/50">
                        <Icon className="h-4 w-4 text-ink-900" />
                    </div>
                </div>
            </CardContent>
        </Card>
    )
}

/** A table header label with an info bubble explaining the field. */
function Hint({
    field,
    children,
    align = 'start',
}: {
    field: SupplierTooltipKey
    children: React.ReactNode
    align?: 'start' | 'center' | 'end'
}) {
    return (
        <span className="inline-flex items-center gap-1">
            {children}
            <InfoTip field={field} align={align} />
        </span>
    )
}

function QuickActionButton({
    icon: Icon,
    label,
}: {
    icon: React.ComponentType<{ className?: string }>
    label: string
}) {
    return (
        <Button
            variant="outline"
            size="sm"
            className="w-full justify-start text-left text-sm"
        >
            <Icon className="h-4 w-4 mr-2" />
            {label}
        </Button>
    )
}
