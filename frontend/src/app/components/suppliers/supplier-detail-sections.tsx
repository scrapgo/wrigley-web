import { useState } from 'react'
import { AlertCircle, Phone, RefreshCw, CheckCircle, XCircle, Loader2, Plus, FileText } from 'lucide-react'

import { Button } from '../ui/button'
import { Badge } from '../ui/badge'
import { Checkbox } from '../ui/checkbox'
import { Skeleton } from '../ui/skeleton'
import { Card, CardContent, CardHeader, CardTitle } from '../ui/card'
import {
    Table,
    TableBody,
    TableCell,
    TableHead,
    TableHeader,
    TableRow,
} from '../ui/table'
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from '../ui/dialog'
import { InfoTip } from '../ui/info-tip'
import { FreshnessBadge } from './freshness-badge'
import { RichText } from './rich-text'
import { adminErrorMessage } from '../../lib/admin-errors'
import { cn } from '../../lib/utils'
import { htmlToText, formatCurrency, formatDate, formatNumber } from '../../lib/supplier-format'
import type { SupplierTooltipKey } from '../../lib/supplier-tooltips'
import {
    catalogLabel,
    useSupplierCallNotesHistory,
    useSupplierCallProspectStatus,
    useSupplierCatalogs,
    useSupplierContacts,
    useSupplierInStockItems,
    useSupplierLinkedDispatchRecords,
    useSupplierOtherProspectInformation,
    useSupplierTargetPricing,
    useSupplierYardCapabilities,
    useDealFormOptions,
    useSubmitDeal,
} from '../../hooks/useSupplierQueries'
import type {
    DataFreshness,
    PaymentStatus,
    SupplierContact,
    SupplierDetail,
    SupplierDispatchRecord,
    SupplierYardCapabilities,
} from '../../lib/supplier-api'
import type { SubmitDealRequest, SubmitDealResponse } from '../../lib/supplier-api'
import { Input } from '../ui/input'
import { Textarea } from '../ui/textarea'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '../ui/select'
import { Label } from '../ui/label'
/*  Shared presentational helpers                                             */
/* -------------------------------------------------------------------------- */

export function DetailField({
    label,
    value,
    richText = false,
    tooltip,
}: {
    label: string
    value: string | null | undefined
    richText?: boolean
    tooltip?: SupplierTooltipKey
}) {
    return (
        <div>
            <dt className="text-xs font-semibold uppercase tracking-wide text-muted-foreground">
                <span className="inline-flex items-center gap-1">
                    {label}
                    {tooltip && <InfoTip field={tooltip} align="start" />}
                </span>
            </dt>
            <dd className="mt-1 text-sm text-ink-800">
                <RichText value={value} richText={richText} />
            </dd>
        </div>
    )
}

/** A label with an info bubble, for table cells and dialog rows. */
function LabelHint({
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

function DetailBlock({
    label,
    value,
    richText = false,
}: {
    label: string
    value: string | null | undefined
    richText?: boolean
}) {
    return (
        <div>
            <dt className="text-xs font-semibold uppercase tracking-wide text-muted-foreground">
                {label}
            </dt>
            <dd className="mt-1 whitespace-pre-wrap text-sm text-ink-800">
                <RichText value={value} richText={richText} />
            </dd>
        </div>
    )
}

/**
 * A card whose header shows a title and the data's freshness, and whose body
 * handles loading and error states for one supplier section.
 */
function DataSection({
    title,
    freshness,
    isLoading,
    isError,
    error,
    onRetry,
    children,
}: {
    title: string
    freshness?: DataFreshness
    isLoading: boolean
    isError: boolean
    error: unknown
    onRetry?: () => void
    children: React.ReactNode
}) {
    return (
        <Card>
            <CardHeader className="flex flex-row items-center justify-between space-y-0">
                <CardTitle className="text-base font-semibold">{title}</CardTitle>
                {!isLoading && freshness && <FreshnessBadge freshness={freshness} />}
            </CardHeader>
            <CardContent>
                {isLoading ? (
                    <SectionSkeleton />
                ) : isError ? (
                    <SectionError error={error} onRetry={onRetry} />
                ) : (
                    children
                )}
            </CardContent>
        </Card>
    )
}

function SectionSkeleton() {
    return (
        <div className="grid grid-cols-1 gap-x-8 gap-y-5 sm:grid-cols-2">
            {[0, 1, 2, 3, 4, 5].map((i) => (
                <div key={i} className="space-y-2">
                    <Skeleton className="h-3 w-24" />
                    <Skeleton className="h-4 w-40" />
                </div>
            ))}
        </div>
    )
}

function SectionError({ error, onRetry }: { error: unknown; onRetry?: () => void }) {
    return (
        <div className="flex flex-col items-start gap-3 text-sm text-muted-foreground">
            <span className="inline-flex items-center gap-2 text-amber-700">
                <AlertCircle className="h-4 w-4 shrink-0" />
                {adminErrorMessage(error)}
            </span>
            {onRetry && (
                <Button variant="outline" size="sm" onClick={onRetry}>
                    <RefreshCw className="h-4 w-4" />
                    Try again
                </Button>
            )}
        </div>
    )
}

/* -------------------------------------------------------------------------- */
/*  Primary contact                                                           */
/* -------------------------------------------------------------------------- */

export function SupplierPrimaryContactCard({ supplier }: { supplier: SupplierDetail }) {
    // Prefer the real "Main?" contact from the Contacts table; fall back to the
    // flat fields carried on the supplier detail record.
    const { data } = useSupplierContacts(supplier.recordId)
    const main = data?.contacts.find((contact) => contact.isMain)

    const contactName = [htmlToText(main?.firstName), htmlToText(main?.lastName)]
        .filter(Boolean)
        .join(' ')
    const name =
        contactName ||
        htmlToText(supplier.mainContactNames[0]) ||
        htmlToText(supplier.leadAssignedTo?.name) ||
        'No contact on file'

    const phone = main?.phone ?? supplier.mainContactPhone
    const email = main?.email ?? supplier.mainEmail
    const title = htmlToText(main?.title)
    const cell = htmlToText(main?.cell)
    const leadName = htmlToText(supplier.leadAssignedTo?.name)

    return (
        <Card>
            <CardHeader className="flex flex-row items-center justify-between space-y-0">
                <CardTitle className="text-base font-semibold">Primary Contact</CardTitle>
                {main && <Badge variant="default">Main</Badge>}
            </CardHeader>
            <CardContent className="space-y-5">
                <div className="flex items-center gap-3">
                    <span className="flex h-11 w-11 shrink-0 items-center justify-center rounded-full bg-brand-500 text-sm font-bold uppercase text-white">
                        {initials(name)}
                    </span>
                    <div className="min-w-0">
                        <p className="truncate font-semibold text-ink-900">{name}</p>
                        {title && (
                            <p className="truncate text-xs text-muted-foreground">{title}</p>
                        )}
                        {leadName && supplier.mainContactNames.length > 0 && (
                            <p className="truncate text-xs text-muted-foreground">
                                Lead: {leadName}
                            </p>
                        )}
                    </div>
                </div>
                <dl className="grid grid-cols-1 gap-x-8 gap-y-5 sm:grid-cols-2">
                    <DetailField label="Phone" value={phone} />
                    <DetailField label="Cell" value={cell} />
                    <DetailField label="Email" value={email} />
                </dl>
                {(phone || cell || email) && (
                    <div className="flex flex-wrap gap-2">
                        {phone && (
                            <Button variant="outline" size="sm" asChild>
                                <a href={`tel:${htmlToText(phone)}`}>
                                    <Phone className="h-4 w-4" />
                                    Call Now
                                </a>
                            </Button>
                        )}
                        {email && (
                            <Button variant="outline" size="sm" asChild>
                                <a href={`mailto:${htmlToText(email)}`}>Send Email</a>
                            </Button>
                        )}
                    </div>
                )}
            </CardContent>
        </Card>
    )
}

function initials(name: string): string {
    const parts = name.trim().split(/\s+/).filter(Boolean)
    if (parts.length === 0) return '?'
    return (parts[0][0] + (parts[1]?.[0] ?? '')).toUpperCase()
}

export function SupplierCallProspectStatusCard({ recordId }: { recordId: number }) {
    const { data, isLoading, isError, error, refetch } = useSupplierCallProspectStatus(recordId)
    const { data: catalogs } = useSupplierCatalogs()
    const status = data?.callProspectStatus

    return (
        <DataSection
            title="Call & Prospect Status"
            freshness={data?.freshness}
            isLoading={isLoading}
            isError={isError}
            error={error}
            onRetry={() => void refetch()}
        >
            {status && (
                <div className="space-y-5">
                    {status.contactWithDecisionMakerMade && (
                        <div className="flex items-center gap-2 rounded-lg border border-brand-200 bg-brand-50/70 px-3 py-2.5 text-sm font-medium text-brand-700">
                            <span aria-hidden>✓</span>
                            {/* Field 197 "Text Connected" — Quickbase rich-text (allowHTML). */}
                            <RichText
                                value={status.contactWithDecisionMakerMade}
                                richText
                                empty=""
                            />
                        </div>
                    )}
                    <dl className="grid grid-cols-1 gap-x-8 gap-y-5 sm:grid-cols-2">
                        {/* Field 192 "Color Status" — Quickbase rich-text (allowHTML). */}
                        <DetailField label="Prospect Status" value={status.prospectStatus} richText />
                        <DetailField
                            label="Last Call Result"
                            value={catalogLabel(catalogs, 'lastCallResults', status.lastCallResult)}
                        />
                        <DetailField
                            label="Supplier Objections"
                            value={catalogLabel(catalogs, 'supplierObjections', status.supplierObjection)}
                        />
                        <DetailField label="Call Back Date" value={formatDate(status.callBackDate)} />
                    </dl>
                    <DetailBlock label="Objection Explained" value={status.objectionExplained} />
                    <DetailBlock label="Call Notes" value={status.callNotes} />
                </div>
            )}
        </DataSection>
    )
}

/* -------------------------------------------------------------------------- */
/*  Yard capabilities                                                         */
/* -------------------------------------------------------------------------- */

const YARD_FIELDS: { key: Exclude<keyof SupplierYardCapabilities, 'recordId'>; label: string }[] = [
    { key: 'crusherOnSite', label: 'Crusher on Site' },
    { key: 'balerOnSite', label: 'Baler on Site' },
    { key: 'loggerOnSite', label: 'Logger on Site' },
    { key: 'hasScale', label: 'Has Scale' },
    { key: 'loadFlatbeds', label: 'Load Flatbeds' },
    { key: 'loadDumps', label: 'Load Dumps' },
    { key: 'loadVanTrailers', label: 'Load Van Trailers' },
    { key: 'hasLoadWrap', label: 'Has Load Wrap' },
    { key: 'mobileCrusher', label: 'Mobile Crusher' },
    { key: 'usesOwnTrucks', label: 'Use Own Trucks' },
    { key: 'canExport', label: 'Can Export' },
    { key: 'railAccess', label: 'Rail Access' },
    { key: 'hasGaylordBoxes', label: 'Has Gaylord Boxes' },
]

export function SupplierYardCapabilitiesCard({ recordId }: { recordId: number }) {
    const { data, isLoading, isError, error, refetch } = useSupplierYardCapabilities(recordId)
    const capabilities = data?.yardCapabilities

    return (
        <DataSection
            title="Yard Capabilities"
            freshness={data?.freshness}
            isLoading={isLoading}
            isError={isError}
            error={error}
            onRetry={() => void refetch()}
        >
            {capabilities && (
                <div className="grid grid-cols-1 gap-2 sm:grid-cols-2">
                    {YARD_FIELDS.map(({ key, label }) => (
                        <YardCapability key={key} label={label} value={capabilities[key]} />
                    ))}
                </div>
            )}
        </DataSection>
    )
}

function YardCapability({ label, value }: { label: string; value: boolean | null }) {
    const checked = value === true
    return (
        <div
            className={cn(
                'flex items-center gap-3 rounded-lg border px-3 py-2',
                checked ? 'border-brand-200 bg-brand-50/60' : 'border-border'
            )}
        >
            <Checkbox
                checked={checked}
                tabIndex={-1}
                aria-readonly
                className="pointer-events-none"
            />
            <span
                className={cn(
                    'text-sm',
                    checked ? 'font-medium text-ink-900' : 'text-muted-foreground'
                )}
            >
                {label}
            </span>
        </div>
    )
}

/* -------------------------------------------------------------------------- */
/*  Target Pricing — Progress Rail                                            */
/* -------------------------------------------------------------------------- */

export function SupplierTargetPricingCard({ recordId }: { recordId: number }) {
    const { data, isLoading, isError, error, refetch } = useSupplierTargetPricing(recordId)
    const pricing = data?.targetPricingProgressRail

    return (
        <DataSection
            title="Target Pricing — Progress Rail"
            freshness={data?.freshness}
            isLoading={isLoading}
            isError={isError}
            error={error}
            onRetry={() => void refetch()}
        >
            {pricing && (
                <Table>
                    <TableHeader>
                        <TableRow>
                            <TableHead>Field</TableHead>
                            <TableHead>Value</TableHead>
                        </TableRow>
                    </TableHeader>
                    <TableBody>
                        <TableRow>
                            <TableCell className="font-medium text-ink-900">
                                <LabelHint field="targetMaterial">Target Material</LabelHint>
                            </TableCell>
                            <TableCell>{pricing.targetMaterial ?? '—'}</TableCell>
                        </TableRow>
                        <TableRow>
                            <TableCell className="font-medium text-ink-900">
                                <LabelHint field="targetUom">Target UOM</LabelHint>
                            </TableCell>
                            <TableCell>{pricing.targetUom ?? '—'}</TableCell>
                        </TableRow>
                        <TableRow>
                            <TableCell className="font-medium text-ink-900">
                                <LabelHint field="targetPoNumber">Target PO Number</LabelHint>
                            </TableCell>
                            <TableCell>{pricing.targetPoNumber ?? '—'}</TableCell>
                        </TableRow>
                        <TableRow>
                            <TableCell className="font-medium text-ink-900">
                                <LabelHint field="trucksPerWeek">Trucks / Week</LabelHint>
                            </TableCell>
                            <TableCell className="text-right">{formatNumber(pricing.trucksPerWeek)}</TableCell>
                        </TableRow>
                        <TableRow>
                            <TableCell className="font-medium text-ink-900">
                                <LabelHint field="targetOffer">Target Offer</LabelHint>
                            </TableCell>
                            <TableCell className="text-right">{formatCurrency(pricing.targetOffer)}</TableCell>
                        </TableRow>
                        <TableRow>
                            <TableCell className="font-medium text-ink-900">
                                <LabelHint field="targetBreakEven">Target Break Even</LabelHint>
                            </TableCell>
                            <TableCell className="text-right">{formatCurrency(pricing.targetBreakEven)}</TableCell>
                        </TableRow>
                        <TableRow>
                            <TableCell className="font-medium text-ink-900">
                                <LabelHint field="targetConsumerPrice">Target Consumer Price</LabelHint>
                            </TableCell>
                            <TableCell className="text-right">{formatCurrency(pricing.targetConsumerPrice)}</TableCell>
                        </TableRow>
                        <TableRow>
                            <TableCell className="font-medium text-ink-900">
                                <LabelHint field="targetFreightPerUom">Target FR / UOM</LabelHint>
                            </TableCell>
                            <TableCell className="text-right">{formatNumber(pricing.targetFreightPerUom)}</TableCell>
                        </TableRow>
                        <TableRow>
                            <TableCell className="font-medium text-ink-900">
                                <LabelHint field="targetFreightCost">Target Freight Cost</LabelHint>
                            </TableCell>
                            <TableCell className="text-right">{formatCurrency(pricing.targetFreightCost)}</TableCell>
                        </TableRow>
                        <TableRow>
                            <TableCell className="font-medium text-ink-900">
                                <LabelHint field="priceChangeFromPrior">Price Change from Prior</LabelHint>
                            </TableCell>
                            <TableCell className="text-right">{formatCurrency(pricing.priceChangeFromPrior)}</TableCell>
                        </TableRow>
                        <TableRow>
                            <TableCell className="font-medium text-ink-900">
                                <LabelHint field="priceInNetTons">Price in Net Tons</LabelHint>
                            </TableCell>
                            <TableCell className="text-right">{formatCurrency(pricing.priceInNetTons)}</TableCell>
                        </TableRow>
                        <TableRow>
                            <TableCell className="font-medium text-ink-900">
                                <LabelHint field="priceInLbs">Price in LBS</LabelHint>
                            </TableCell>
                            <TableCell className="text-right">{formatCurrency(pricing.priceInLbs)}</TableCell>
                        </TableRow>
                        <TableRow>
                            <TableCell className="font-medium text-ink-900">
                                <LabelHint field="priceInCwt">Price in CWT</LabelHint>
                            </TableCell>
                            <TableCell className="text-right">{formatCurrency(pricing.priceInCwt)}</TableCell>
                        </TableRow>
                        <TableRow>
                            <TableCell className="font-medium text-ink-900">
                                <LabelHint field="priceInGrossTons">Price in Gross Tons</LabelHint>
                            </TableCell>
                            <TableCell className="text-right">{formatCurrency(pricing.priceInGrossTons)}</TableCell>
                        </TableRow>
                    </TableBody>
                </Table>
            )}
        </DataSection>
    )
}

/* -------------------------------------------------------------------------- */
/*  In-stock items (Materials Pricing)                                        */
/* -------------------------------------------------------------------------- */

export function SupplierInStockItemsCard({ recordId }: { recordId: number }) {
    const { data, isLoading, isError, error, refetch } = useSupplierInStockItems(recordId)
    const { data: catalogs } = useSupplierCatalogs()
    const items = data?.items ?? []
    const totalVolume = items.reduce<number | null>(
        (sum, item) => (item.volume == null ? sum : (sum ?? 0) + item.volume),
        null
    )

    return (
        <DataSection
            title="In-Stock Items"
            freshness={data?.freshness}
            isLoading={isLoading}
            isError={isError}
            error={error}
            onRetry={() => void refetch()}
        >
            {items.length === 0 ? (
                <p className="text-sm text-muted-foreground">No in-stock items recorded.</p>
            ) : (
                <>
                    <div className="mb-4 flex flex-wrap items-center gap-2">
                        <Badge variant="outline">
                            {items.length} {items.length === 1 ? 'item' : 'items'}
                        </Badge>
                        {totalVolume != null && (
                            <Badge variant="neutral">
                                Total volume: {formatNumber(totalVolume)}
                            </Badge>
                        )}
                    </div>
                    <div className="overflow-x-auto">
                    <Table>
                        <TableHeader>
                            <TableRow>
                                <TableHead>
                                    <LabelHint field="materialType">Material Type</LabelHint>
                                </TableHead>
                                <TableHead>
                                    <LabelHint field="packaging">Packaging</LabelHint>
                                </TableHead>
                                <TableHead>
                                    <LabelHint field="unitOfMeasure">UOM</LabelHint>
                                </TableHead>
                                <TableHead className="text-right">
                                    <LabelHint field="weight" align="end">
                                        Weight
                                    </LabelHint>
                                </TableHead>
                                <TableHead className="text-right">
                                    <LabelHint field="targetOffer" align="end">
                                        Target Offer
                                    </LabelHint>
                                </TableHead>
                                <TableHead>
                                    <LabelHint field="truckType">Truck Type</LabelHint>
                                </TableHead>
                                <TableHead className="text-right">
                                    <LabelHint field="trucksPerWeek" align="end">
                                        Trucks / WK
                                    </LabelHint>
                                </TableHead>
                                <TableHead className="text-right">
                                    <LabelHint field="volume" align="end">
                                        Volume
                                    </LabelHint>
                                </TableHead>
                            </TableRow>
                        </TableHeader>
                        <TableBody>
                            {items.map((item) => (
                                <TableRow key={item.recordId}>
                                    <TableCell className="font-medium text-ink-900">
                                        {catalogLabel(catalogs, 'materialTypes', item.materialType)}
                                    </TableCell>
                                    <TableCell>
                                        {catalogLabel(catalogs, 'preparations', item.packaging)}
                                    </TableCell>
                                    <TableCell>
                                        {catalogLabel(catalogs, 'unitsOfMeasure', item.unitOfMeasure)}
                                    </TableCell>
                                    <TableCell className="text-right">
                                        {formatNumber(item.weight)}
                                    </TableCell>
                                    <TableCell className="text-right">
                                        {formatCurrency(item.targetOffer)}
                                    </TableCell>
                                    <TableCell>
                                        {catalogLabel(catalogs, 'truckTypes', item.truckType)}
                                    </TableCell>
                                    <TableCell className="text-right">
                                        {formatNumber(item.trucksPerWeek)}
                                    </TableCell>
                                    <TableCell className="text-right">
                                        {formatNumber(item.volume)}
                                    </TableCell>
                                </TableRow>
                            ))}
                        </TableBody>
                    </Table>
                    </div>
                </>
            )}
        </DataSection>
    )
}

/* -------------------------------------------------------------------------- */
/*  Contacts                                                                  */
/* -------------------------------------------------------------------------- */

export function SupplierContactsCard({ recordId }: { recordId: number }) {
    const { data, isLoading, isError, error, refetch } = useSupplierContacts(recordId)
    const contacts = data?.contacts ?? []

    return (
        <DataSection
            title="Contacts"
            freshness={data?.freshness}
            isLoading={isLoading}
            isError={isError}
            error={error}
            onRetry={() => void refetch()}
        >
            {contacts.length === 0 ? (
                <p className="text-sm text-muted-foreground">No contacts on file.</p>
            ) : (
                <ul className="space-y-3">
                    {contacts.map((contact) => (
                        <SupplierContactRow key={contact.recordId} contact={contact} />
                    ))}
                </ul>
            )}
        </DataSection>
    )
}

function SupplierContactRow({ contact }: { contact: SupplierContact }) {
    const name =
        [contact.firstName, contact.lastName]
            .map((part) => htmlToText(part) ?? '')
            .filter(Boolean)
            .join(' ') || 'Unnamed contact'

    return (
        <li className="rounded-lg border border-border p-4">
            <div className="flex items-start gap-3">
                <span className="flex h-10 w-10 shrink-0 items-center justify-center rounded-full bg-brand-500 text-xs font-bold uppercase text-white">
                    {initials(name)}
                </span>
                <div className="min-w-0 flex-1">
                    <div className="flex flex-wrap items-center gap-2">
                        <p className="truncate font-semibold text-ink-900">{name}</p>
                        {contact.isMain && <Badge variant="default">Main</Badge>}
                    </div>
                    {contact.title && (
                        <p className="truncate text-xs text-muted-foreground">
                            {htmlToText(contact.title)}
                        </p>
                    )}
                    <div className="mt-2 flex flex-wrap gap-x-4 gap-y-1 text-sm text-ink-800">
                        {contact.phone && (
                            <a className="hover:underline" href={`tel:${htmlToText(contact.phone)}`}>
                                {htmlToText(contact.phone)}
                            </a>
                        )}
                        {contact.cell && (
                            <a className="hover:underline" href={`tel:${htmlToText(contact.cell)}`}>
                                {htmlToText(contact.cell)} (cell)
                            </a>
                        )}
                        {contact.email && (
                            <a
                                className="hover:underline"
                                href={`mailto:${htmlToText(contact.email)}`}
                            >
                                {htmlToText(contact.email)}
                            </a>
                        )}
                    </div>
                    {contact.notes && (
                        <div className="mt-2 text-sm text-muted-foreground">
                            <RichText value={contact.notes} />
                        </div>
                    )}
                </div>
            </div>
        </li>
    )
}

/* -------------------------------------------------------------------------- */
/*  Call notes history                                                       */
/* -------------------------------------------------------------------------- */

export function SupplierCallNotesHistoryCard({ recordId }: { recordId: number }) {
    const { data, isLoading, isError, error, refetch } = useSupplierCallNotesHistory(recordId)
    const notes = data?.notes ?? []

    return (
        <DataSection
            title="Call Notes History"
            freshness={data?.freshness}
            isLoading={isLoading}
            isError={isError}
            error={error}
            onRetry={() => void refetch()}
        >
            {notes.length === 0 ? (
                <p className="text-sm text-muted-foreground">No call notes yet.</p>
            ) : (
                <ol className="space-y-4">
                    {notes.map((note) => (
                        <li key={note.recordId} className="border-l-2 border-brand-200 pl-4">
                            <p className="text-xs font-medium uppercase tracking-wide text-muted-foreground">
                                {formatDate(note.dateCreated) ?? 'No date'}
                            </p>
                            <div className="mt-1 whitespace-pre-wrap text-sm text-ink-800">
                                <RichText value={note.notes} />
                            </div>
                        </li>
                    ))}
                </ol>
            )}
        </DataSection>
    )
}

/* -------------------------------------------------------------------------- */
/*  Other Prospect Information (Documents & Other)                            */
/* -------------------------------------------------------------------------- */

export function SupplierOtherProspectInformationCard({ recordId }: { recordId: number }) {
    const { data, isLoading, isError, error, refetch } = useSupplierOtherProspectInformation(recordId)
    const info = data?.otherProspectInformation
    const activity = info?.latestActivity

    return (
        <DataSection
            title="Other Prospect Information"
            freshness={data?.freshness}
            isLoading={isLoading}
            isError={isError}
            error={error}
            onRetry={() => void refetch()}
        >
            {info && (
                <div className="space-y-5">
                    <dl className="grid grid-cols-1 gap-x-8 gap-y-5 sm:grid-cols-2">
                        <DetailField label="Lead Source" value={htmlToText(info.leadSource)} />
                        <DetailField
                            label="Last Reassigned Supplier"
                            value={htmlToText(info.lastReassignedSupplier)}
                        />
                        <DetailField
                            label="Related Supplier (Office)"
                            value={htmlToText(info.relatedSupplierOffice)}
                        />
                        <DetailField label="Last Modified By" value={htmlToText(info.lastModifiedBy)} />
                        <DetailField
                            label="Out of Business"
                            value={
                                info.outOfBusiness == null ? null : info.outOfBusiness ? 'Yes' : 'No'
                            }
                        />
                    </dl>
                    <div className="rounded-lg border border-border p-4">
                        <p className="text-xs font-semibold uppercase tracking-wide text-muted-foreground">
                            Most Recent Activity
                        </p>
                        {activity ? (
                            <dl className="mt-2 grid grid-cols-1 gap-x-8 gap-y-3 sm:grid-cols-2">
                                <DetailField
                                    label="Assigned To"
                                    value={htmlToText(activity.supplierAssignedTo)}
                                />
                                <DetailField
                                    label="Date"
                                    value={formatDate(activity.lastReassigned)}
                                />
                            </dl>
                        ) : (
                            <p className="mt-2 text-sm text-muted-foreground">
                                No activity recorded.
                            </p>
                        )}
                    </div>
                </div>
            )}
        </DataSection>
    )
}

/* -------------------------------------------------------------------------- */
/*  Linked ITS dispatch records (Documents & Other)                           */
/* -------------------------------------------------------------------------- */

export function SupplierDispatchRecordsCard({ recordId }: { recordId: number }) {
    const { data, isLoading, isError, error, refetch } = useSupplierLinkedDispatchRecords(recordId)
    const { data: catalogs } = useSupplierCatalogs()
    const records = data?.dispatchRecords ?? []

    return (
        <DataSection
            title="Linked ITS Dispatch Records"
            freshness={data?.freshness}
            isLoading={isLoading}
            isError={isError}
            error={error}
            onRetry={() => void refetch()}
        >
            {records.length === 0 ? (
                <p className="text-sm text-muted-foreground">No linked dispatch records.</p>
            ) : (
                <>
                    <div className="mb-4 flex flex-wrap items-center gap-2">
                        <Badge variant="outline">
                            {records.length} {records.length === 1 ? 'record' : 'records'}
                        </Badge>
                    </div>
                    <div className="overflow-x-auto">
                        <Table>
                            <TableHeader>
                                <TableRow>
                                    <TableHead>
                                        <LabelHint field="loadNumber">Load #</LabelHint>
                                    </TableHead>
                                    <TableHead>
                                        <LabelHint field="consumer">Consumer</LabelHint>
                                    </TableHead>
                                    <TableHead>
                                        <LabelHint field="carrierDriver">Carrier / Driver</LabelHint>
                                    </TableHead>
                                    <TableHead>
                                        <LabelHint field="material">Material</LabelHint>
                                    </TableHead>
                                    <TableHead className="text-right">
                                        <LabelHint field="weight" align="end">
                                            Weight
                                        </LabelHint>
                                    </TableHead>
                                    <TableHead>
                                        <LabelHint field="shipDate">Ship Date</LabelHint>
                                    </TableHead>
                                    <TableHead>
                                        <LabelHint field="deliveryDate">Del Date</LabelHint>
                                    </TableHead>
                                    <TableHead>
                                        <LabelHint field="status">Status</LabelHint>
                                    </TableHead>
                                    <TableHead>
                                        <LabelHint field="paymentStatus">Payment</LabelHint>
                                    </TableHead>
                                    <TableHead className="text-right">
                                        <LabelHint field="buyPrice" align="end">
                                            Buy Price
                                        </LabelHint>
                                    </TableHead>
                                    <TableHead className="text-right">
                                        <LabelHint field="salePrice" align="end">
                                            Sale Price
                                        </LabelHint>
                                    </TableHead>
                                    <TableHead className="text-right">
                                        <LabelHint field="grossProfit" align="end">
                                            Gross Profit
                                        </LabelHint>
                                    </TableHead>
                                    <TableHead className="text-right">
                                        <LabelHint field="paymentAmount" align="end">
                                            Payment Amount
                                        </LabelHint>
                                    </TableHead>
                                    <TableHead className="text-right">Details</TableHead>
                                </TableRow>
                            </TableHeader>
                            <TableBody>
                                {records.map((record) => (
                                    <SupplierDispatchRecordRow
                                        key={record.recordId}
                                        record={record}
                                        statusLabel={catalogLabel(
                                            catalogs,
                                            'dispatchStatuses',
                                            record.status
                                        )}
                                    />
                                ))}
                            </TableBody>
                        </Table>
                    </div>
                </>
            )}
        </DataSection>
    )
}

const PAYMENT_STATUS_VARIANT: Record<PaymentStatus, 'success' | 'warning' | 'neutral' | 'outline'> = {
    Paid: 'success',
    Scheduled: 'warning',
    Unscheduled: 'neutral',
    NotApplicable: 'outline',
}

function PaymentStatusBadge({ status }: { status: PaymentStatus | null }) {
    if (!status) return <span className="text-muted-foreground">—</span>
    return <Badge variant={PAYMENT_STATUS_VARIANT[status]}>{status}</Badge>
}

function SupplierDispatchRecordRow({
    record,
    statusLabel,
}: {
    record: SupplierDispatchRecord
    statusLabel: string | null
}) {
    return (
        <TableRow>
            <TableCell className="font-medium text-ink-900">
                {htmlToText(record.loadNumber) ?? '—'}
            </TableCell>
            <TableCell>{htmlToText(record.consumer) ?? '—'}</TableCell>
            <TableCell>{htmlToText(record.carrierDriver) ?? '—'}</TableCell>
            <TableCell>{htmlToText(record.material) ?? '—'}</TableCell>
            <TableCell className="text-right">{formatNumber(record.weight)}</TableCell>
            <TableCell>{formatDate(record.shipDate) ?? '—'}</TableCell>
            <TableCell>{formatDate(record.deliveryDate) ?? '—'}</TableCell>
            <TableCell>
                {statusLabel ? <Badge variant="neutral">{statusLabel}</Badge> : '—'}
            </TableCell>
            <TableCell>
                <PaymentStatusBadge status={record.paymentStatus} />
            </TableCell>
            <TableCell className="text-right">{formatCurrency(record.buyPrice)}</TableCell>
            <TableCell className="text-right">{formatCurrency(record.salePrice)}</TableCell>
            <TableCell className="text-right">{formatCurrency(record.grossProfit)}</TableCell>
            <TableCell className="text-right font-medium text-ink-900">
                {formatCurrency(record.paymentAmount)}
            </TableCell>
            <TableCell className="text-right">
                <DispatchDetailsButton record={record} statusLabel={statusLabel} />
            </TableCell>
        </TableRow>
    )
}

function DispatchDetailsButton({
    record,
    statusLabel,
}: {
    record: SupplierDispatchRecord
    statusLabel: string | null
}) {
    const [open, setOpen] = useState(false)

    return (
        <>
            <Button variant="ghost" size="sm" onClick={() => setOpen(true)}>
                View
            </Button>
            <Dialog open={open} onOpenChange={setOpen}>
                <DialogContent className="max-h-[85vh] max-w-2xl overflow-y-auto">
                    <DialogHeader>
                        <DialogTitle>
                            Load #{htmlToText(record.loadNumber) ?? record.recordId}
                        </DialogTitle>
                        <DialogDescription>
                            {statusLabel ? `Status: ${statusLabel}` : 'ITS dispatch record'}
                        </DialogDescription>
                    </DialogHeader>
                    <dl className="grid grid-cols-1 gap-x-8 gap-y-4 sm:grid-cols-2">
                        <DetailField label="Consumer" value={htmlToText(record.consumer)} />
                        <DetailField
                            label="Carrier / Driver"
                            value={htmlToText(record.carrierDriver)}
                        />
                        <DetailField label="Material" value={htmlToText(record.material)} />
                        <DetailField
                            label="Weight (NT)"
                            value={formatNumber(record.weight)}
                            tooltip="weight"
                        />
                        <DetailField
                            label="Ship Date"
                            value={formatDate(record.shipDate)}
                            tooltip="shipDate"
                        />
                        <DetailField
                            label="Delivery Date"
                            value={formatDate(record.deliveryDate)}
                            tooltip="deliveryDate"
                        />
                        <DetailField label="Status" value={statusLabel} tooltip="status" />
                        <DetailField
                            label="Payment Status"
                            value={record.paymentStatus}
                            tooltip="paymentStatus"
                        />
                        <DetailField
                            label="Buy Price"
                            value={formatCurrency(record.buyPrice)}
                            tooltip="buyPrice"
                        />
                        <DetailField
                            label="Sale Price"
                            value={formatCurrency(record.salePrice)}
                            tooltip="salePrice"
                        />
                        <DetailField
                            label="Gross Profit"
                            value={formatCurrency(record.grossProfit)}
                            tooltip="grossProfit"
                        />
                        <DetailField
                            label="Payment Amount"
                            value={formatCurrency(record.paymentAmount)}
                            tooltip="paymentAmount"
                        />
                        <DetailField
                            label="Payment Date"
                            value={formatDate(record.paymentDate)}
                            tooltip="paymentDate"
                        />
                        <DetailField
                            label="Total Commissions"
                            value={formatCurrency(record.totalCommissions)}
                            tooltip="totalCommissions"
                        />
                        <DetailField
                            label="Freight Commission Expense"
                            value={formatCurrency(record.totalFreightCommissionExpense)}
                            tooltip="totalFreightCommissionExpense"
                        />
                        <DetailField
                            label="Carrier Fee"
                            value={formatCurrency(record.carrierFee)}
                            tooltip="carrierFee"
                        />
                        <DetailField
                            label="Dead Freight"
                            value={formatCurrency(record.deadFreight)}
                            tooltip="deadFreight"
                        />
                        <DetailField
                            label="Dead Freight Exempt"
                            value={
                                record.supplierIsDeadFreightExempt == null
                                    ? null
                                    : record.supplierIsDeadFreightExempt
                                      ? 'Yes'
                                      : 'No'
                            }
                            tooltip="supplierIsDeadFreightExempt"
                        />
                        <DetailField
                            label="Total Gross Sales Revenue"
                            value={formatCurrency(record.totalGrossSalesRevenue)}
                            tooltip="totalGrossSalesRevenue"
                        />
                        <DetailField
                            label="Scale Ticket #"
                            value={htmlToText(record.scaleTicketNumber)}
                            tooltip="scaleTicketNumber"
                        />
                        <DetailField
                            label="Shipper PO #s"
                            value={htmlToText(record.shipperPoNumbers)}
                            tooltip="shipperPoNumbers"
                        />
                        <DetailField
                            label="Equipment Type"
                            value={htmlToText(record.equipmentType)}
                            tooltip="equipmentType"
                        />
                        <DetailField
                            label="Total Gross Weight"
                            value={formatNumber(record.totalGrossWt)}
                            tooltip="totalGrossWt"
                        />
                        <DetailField
                            label="Total Tare Weight"
                            value={formatNumber(record.totalTareWt)}
                            tooltip="totalTareWt"
                        />
                        <DetailField
                            label="Total Net Weight"
                            value={formatNumber(record.totalNetWt)}
                            tooltip="totalNetWt"
                        />
                        <DetailField
                            label="Minimum Weight"
                            value={formatNumber(record.minimumWeight)}
                            tooltip="minimumWeight"
                        />
                        <DetailField
                            label="Dead Freight via Cietrade"
                            value={formatCurrency(record.totalDeadFreightViaCietrade)}
                            tooltip="totalDeadFreightViaCietrade"
                        />
                        <DetailField
                            label="Pay Date Override"
                            value={formatDate(record.payDateOverride)}
                            tooltip="payDateOverride"
                        />
                    </dl>
                </DialogContent>
            </Dialog>
        </>
    )
}

/* -------------------------------------------------------------------------- */
/*  Header status badges                                                      */
/* -------------------------------------------------------------------------- */

/** Prospect status and last call result badges for the page header (data-driven, self-fetching). */
export function SupplierStatusBadges({ recordId }: { recordId: number }) {
    const { data } = useSupplierCallProspectStatus(recordId)
    const { data: catalogs } = useSupplierCatalogs()
    const status = data?.callProspectStatus
    if (!status) return null

    const prospectStatus = htmlToText(status.prospectStatus)
    const lastCall = catalogLabel(catalogs, 'lastCallResults', status.lastCallResult)
    if (!prospectStatus && !lastCall) return null

    return (
        <>
            {prospectStatus && <Badge variant="default">{prospectStatus}</Badge>}
            {lastCall && <Badge variant="neutral">{lastCall}</Badge>}
        </>
    )
}

/* -------------------------------------------------------------------------- */
/*  Deal Opportunities                                                        */
/* -------------------------------------------------------------------------- */

interface DealSubmissionState {
    step: 'form' | 'submitting' | 'success' | 'error'
    response?: SubmitDealResponse
    error?: unknown
}

export function SupplierDealOpportunitiesCard({ recordId }: { recordId: number }) {
    const { data: formOptionsData, isLoading: optionsLoading, isError: optionsError, error: optionsErr } = useDealFormOptions()
    const submitDealMutation = useSubmitDeal()
    const [submissionState, setSubmissionState] = useState<DealSubmissionState>({ step: 'form' })
    const [formData, setFormData] = useState<SubmitDealRequest>({
        materialType: '',
        materialTypeOther: '',
        quantity: undefined,
        unit: '',
        quantityText: '',
        packaging: '',
        readyToShipBy: '',
        askingPrice: undefined,
        askingPriceUnit: '',
        askingPriceText: '',
        notes: '',
    })

    const formOptions = formOptionsData
    const materialTypes = formOptions?.materialTypes.filter((m) => m.available) ?? []
    const packagings = formOptions?.packagings.filter((p) => p.available) ?? []
    const units = formOptions?.units.filter((u) => u.available) ?? []

    const handleSubmit = async (e: React.FormEvent) => {
        e.preventDefault()
        setSubmissionState({ step: 'submitting' })

        // Generate idempotency key
        const idempotencyKey = crypto.randomUUID()

        try {
            const response = await submitDealMutation.mutateAsync({
                recordId,
                request: formData,
                idempotencyKey,
            })
            setSubmissionState({ step: 'success', response })
        } catch (error) {
            setSubmissionState({ step: 'error', error })
        }
    }

    const handleChange = (field: keyof SubmitDealRequest, value: string | number | undefined) => {
        setFormData((prev) => ({ ...prev, [field]: value }))
    }

    const handleReset = () => {
        setFormData({
            materialType: '',
            materialTypeOther: '',
            quantity: undefined,
            unit: '',
            quantityText: '',
            packaging: '',
            readyToShipBy: '',
            askingPrice: undefined,
            askingPriceUnit: '',
            askingPriceText: '',
            notes: '',
        })
        setSubmissionState({ step: 'form' })
    }

    const selectedMaterialType = materialTypes.find((m) => m.code === formData.materialType)
    const showOtherMaterial = selectedMaterialType?.requiresOtherText

    if (optionsLoading) {
        return (
            <DataSection
                title="Submit a Deal"
                isLoading={true}
                isError={false}
                error={null}
            >
                <SectionSkeleton />
            </DataSection>
        )
    }

    if (optionsError) {
        return (
            <DataSection
                title="Submit a Deal"
                isLoading={false}
                isError={true}
                error={optionsErr}
            >
                <SectionError error={optionsErr} />
            </DataSection>
        )
    }

    if (submissionState.step === 'success' && submissionState.response) {
        const response = submissionState.response
        return (
            <DataSection title="Submit a Deal" isLoading={false} isError={false} error={null}>
                <div className="space-y-4">
                    <div className="flex items-center gap-3 rounded-lg border border-brand-200 bg-brand-50/70 p-4">
                        <CheckCircle className="h-6 w-6 shrink-0 text-brand-600" />
                        <div>
                            <p className="font-medium text-ink-900">Deal submitted successfully!</p>
                            <p className="text-sm text-muted-foreground">
                                Deal ID: {response.dealId ?? response.dealRecordId}
                                {response.inventoryLineCreated ? ' · Inventory line created' : ' · No inventory line (quantity needed for scoring)'}
                            </p>
                            {response.agentStatus && (
                                <p className="text-sm text-muted-foreground mt-1">
                                    Agent Status: <span className="font-medium">{response.agentStatus}</span>
                                </p>
                            )}
                        </div>
                    </div>
                    <Button variant="outline" size="sm" onClick={handleReset}>
                        <Plus className="h-4 w-4" />
                        Submit Another Deal
                    </Button>
                </div>
            </DataSection>
        )
    }

    if (submissionState.step === 'error') {
        return (
            <DataSection title="Submit a Deal" isLoading={false} isError={false} error={null}>
                <div className="space-y-4">
                    <div className="flex items-center gap-3 rounded-lg border border-red-200 bg-red-50/70 p-4">
                        <XCircle className="h-6 w-6 shrink-0 text-red-600" />
                        <div>
                            <p className="font-medium text-red-900">Failed to submit deal</p>
                            <p className="text-sm text-red-700">{adminErrorMessage(submissionState.error)}</p>
                        </div>
                    </div>
                    <Button variant="outline" size="sm" onClick={() => setSubmissionState({ step: 'form' })}>
                        Try Again
                    </Button>
                </div>
            </DataSection>
        )
    }

    // Default: show the form
    return (
        <DataSection title="Submit a Deal" isLoading={false} isError={false} error={null}>
            <form onSubmit={handleSubmit} className="space-y-6">
                {/* Material Type */}
                <div className="space-y-2">
                    <Label htmlFor="materialType">Material Type <span className="text-red-500">*</span></Label>
                    <Select
                        value={formData.materialType}
                        onValueChange={(value) => handleChange('materialType', value)}
                        disabled={submissionState.step === 'submitting'}
                    >
                        <SelectTrigger>
                            <SelectValue placeholder="Select material type" />
                        </SelectTrigger>
                        <SelectContent>
                            {materialTypes.map((material) => (
                                <SelectItem key={material.code} value={material.code} disabled={!material.available}>
                                    {material.label} {!material.available && '(unavailable)'}
                                </SelectItem>
                            ))}
                        </SelectContent>
                    </Select>
                    <p className="text-xs text-muted-foreground">
                        Choose the type of material you're offering.
                    </p>
                </div>

                {/* Other Material Type */}
                {showOtherMaterial && (
                    <div className="space-y-2">
                        <Label htmlFor="materialTypeOther">Material Description <span className="text-red-500">*</span></Label>
                        <Input
                            id="materialTypeOther"
                            value={formData.materialTypeOther ?? ''}
                            onChange={(e) => handleChange('materialTypeOther', e.target.value)}
                            placeholder="Describe the material (e.g., 'Cast Iron Engine Blocks')"
                            disabled={submissionState.step === 'submitting'}
                            required
                        />
                        <p className="text-xs text-muted-foreground">
                            Required when selecting "Other" as the material type.
                        </p>
                    </div>
                )}

                <hr className="border-border my-4" />

                {/* Quantity & Unit */}
                <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
                    <div className="space-y-2">
                        <Label htmlFor="quantityText">Quantity <span className="text-red-500">*</span></Label>
                        <Input
                            id="quantityText"
                            value={formData.quantityText ?? ''}
                            onChange={(e) => handleChange('quantityText', e.target.value)}
                            placeholder="e.g., 20 NT, 40,000 lbs, 15 pcs"
                            disabled={submissionState.step === 'submitting'}
                            required
                        />
                        <p className="text-xs text-muted-foreground">
                            Enter quantity with unit (e.g., "20 NT", "40000 lbs", "15 pieces").
                        </p>
                    </div>

                    <div className="space-y-2">
                        <Label htmlFor="unit">Unit</Label>
                        <Select
                            value={formData.unit}
                            onValueChange={(value) => handleChange('unit', value)}
                            disabled={submissionState.step === 'submitting'}
                        >
                            <SelectTrigger>
                                <SelectValue placeholder="Auto-detected from quantity" />
                            </SelectTrigger>
                            <SelectContent>
                                {units.map((unit) => (
                                    <SelectItem key={unit.code} value={unit.code} disabled={!unit.available}>
                                        {unit.label}
                                    </SelectItem>
                                ))}
                            </SelectContent>
                        </Select>
                        <p className="text-xs text-muted-foreground">
                            Optional: will be auto-detected from quantity text.
                        </p>
                    </div>
                </div>

                {/* Packaging */}
                <div className="space-y-2">
                    <Label htmlFor="packaging">Packaging / Preparation <span className="text-red-500">*</span></Label>
                    <Select
                        value={formData.packaging}
                        onValueChange={(value) => handleChange('packaging', value)}
                        disabled={submissionState.step === 'submitting'}
                    >
                        <SelectTrigger>
                            <SelectValue placeholder="Select packaging" />
                        </SelectTrigger>
                        <SelectContent>
                            {packagings.map((packaging) => (
                                <SelectItem key={packaging.code} value={packaging.code} disabled={!packaging.available}>
                                    {packaging.label} {!packaging.available && '(unavailable)'}
                                </SelectItem>
                            ))}
                        </SelectContent>
                    </Select>
                </div>

                {/* Ready to Ship By */}
                <div className="space-y-2">
                    <Label htmlFor="readyToShipBy">Ready to Ship By <span className="text-red-500">*</span></Label>
                    <Input
                        id="readyToShipBy"
                        type="date"
                        value={formData.readyToShipBy ?? ''}
                        onChange={(e) => handleChange('readyToShipBy', e.target.value)}
                        min={new Date().toISOString().split('T')[0]}
                        disabled={submissionState.step === 'submitting'}
                        required
                    />
                    <p className="text-xs text-muted-foreground">
                        Earliest date the material can be shipped (America/Chicago timezone).
                    </p>
                </div>

                <hr className="border-border my-4" />

                {/* Asking Price */}
                <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
                    <div className="space-y-2">
                        <Label htmlFor="askingPriceText">Asking Price <span className="text-red-500">*</span></Label>
                        <Input
                            id="askingPriceText"
                            value={formData.askingPriceText ?? ''}
                            onChange={(e) => handleChange('askingPriceText', e.target.value)}
                            placeholder="e.g., $195/NT, 195 per ton, $0.12/lb"
                            disabled={submissionState.step === 'submitting'}
                            required
                        />
                        <p className="text-xs text-muted-foreground">
                            Enter price with unit (e.g., "$195/NT", "195 per ton", "$0.12/lb").
                        </p>
                    </div>

                    <div className="space-y-2">
                        <Label htmlFor="askingPriceUnit">Price Unit</Label>
                        <Select
                            value={formData.askingPriceUnit}
                            onValueChange={(value) => handleChange('askingPriceUnit', value)}
                            disabled={submissionState.step === 'submitting'}
                        >
                            <SelectTrigger>
                                <SelectValue placeholder="Auto-detected from price" />
                            </SelectTrigger>
                            <SelectContent>
                                {units.map((unit) => (
                                    <SelectItem key={unit.code} value={unit.code} disabled={!unit.available}>
                                        {unit.label}
                                    </SelectItem>
                                ))}
                            </SelectContent>
                        </Select>
                        <p className="text-xs text-muted-foreground">
                            Optional: will be auto-detected from price text.
                        </p>
                    </div>
                </div>

                {/* Notes */}
                <div className="space-y-2">
                    <Label htmlFor="notes">Notes</Label>
                    <Textarea
                        id="notes"
                        value={formData.notes ?? ''}
                        onChange={(e) => handleChange('notes', e.target.value)}
                        placeholder="Gate code, forklift availability, special instructions..."
                        disabled={submissionState.step === 'submitting'}
                        rows={3}
                        maxLength={4000}
                    />
                    <p className="text-xs text-muted-foreground">
                        Optional. Up to 4,000 characters.
                    </p>
                </div>

                {/* Submit Button */}
                <div className="flex flex-col gap-3 sm:flex-row">
                    <Button
                        type="submit"
                        disabled={submissionState.step === 'submitting'}
                        className="w-full sm:w-auto"
                        size="lg"
                    >
                        {submissionState.step === 'submitting' ? (
                            <>
                                <Loader2 className="h-4 w-4 animate-spin" />
                                Submitting...
                            </>
                        ) : (
                            <>
                                <FileText className="h-4 w-4" />
                                Submit Deal
                            </>
                        )}
                    </Button>
                    <Button
                        type="button"
                        variant="outline"
                        onClick={handleReset}
                        disabled={submissionState.step === 'submitting'}
                        className="w-full sm:w-auto"
                    >
                        Clear Form
                    </Button>
                </div>
            </form>
        </DataSection>
    )
}
