import { useEffect, useRef, useState } from 'react'
import { Link } from '@tanstack/react-router'
import { ChevronDown, ChevronUp, ExternalLink, Eye } from 'lucide-react'

import { formatCurrency, formatDate } from '../../lib/supplier-format'
import { getDealsLastVisit, setDealsLastVisit, hasNewDealsSinceLastVisit } from '../../lib/deal-storage'
import {
    Table,
    TableBody,
    TableCell,
    TableHead,
    TableHeader,
    TableRow,
} from '../ui/table'
import { Button } from '../ui/button'
import { Badge } from '../ui/badge'
import type { DealListItem, DealListResponse } from '../../lib/supplier-api'
import { DealDetailsDialog } from './deal-details-dialog'

const STATUS_VARIANT: Record<string, 'success' | 'warning' | 'neutral' | 'default' | 'outline'> = {
    'Deal Uploaded': 'default',
    'Assigned to AM': 'warning',
    'Deal Qualified': 'success',
    'Need Freight and Price': 'neutral',
    'Need Price and Need Freight': 'neutral',
    'Need Price': 'neutral',
    'Need Freight': 'neutral',
}

const SORT_FIELDS = [
    { value: 'DateCreated', label: 'Date Created' },
    { value: 'RecordId', label: 'Record ID' },
    { value: 'DealId', label: 'Deal ID' },
    { value: 'Status', label: 'Status' },
    { value: 'TargetPrice', label: 'Target Price' },
    { value: 'SupplierAccount', label: 'Supplier' },
] as const

type DealPipelineTableParams = {
    status?: string[]
    supplierId?: number
    dateFrom?: string
    dateTo?: string
    search?: string
    sortBy?: string
    sortDir?: 'asc' | 'desc'
    skip?: number
    top?: number
}

interface DealPipelineTableProps {
    data: DealListResponse | undefined
    isLoading: boolean
    params: DealPipelineTableParams
    onParamsChange: (params: DealPipelineTableParams) => void
}

function SortableHeader({ column, sortBy, sortDir, onSort }: {
    column: typeof SORT_FIELDS[number]
    sortBy?: string
    sortDir?: 'asc' | 'desc'
    onSort: (field: string) => void
}) {
    const isActive = sortBy === column.value
    return (
        <TableHead className="cursor-pointer select-none">
            <button
                onClick={() => onSort(column.value)}
                className="flex items-center gap-1 text-xs font-semibold uppercase tracking-wide text-muted-foreground hover:text-ink-900"
            >
                {column.label}
                {isActive ? (
                    sortDir === 'asc' ? <ChevronUp className="h-3 w-3" /> : <ChevronDown className="h-3 w-3" />
                ) : (
                    <ChevronUp className="h-3 w-3 opacity-20" />
                )}
            </button>
        </TableHead>
    )
}

function DealPipelineRow({
    deal,
    lastVisit,
    onShowDetails,
}: {
    deal: DealListItem
    lastVisit: string | null
    onShowDetails: (deal: DealListItem) => void
}) {
    const isNew = deal.dateCreated && hasNewDealsSinceLastVisit([deal], lastVisit)

    return (
        <TableRow className="transition-colors hover:bg-muted/50">
            <TableCell className="w-20 text-center">
                <div className="flex items-center justify-center gap-1">
                    <Button
                        variant="ghost"
                        size="sm"
                        className="p-1.5"
                        title="View deal details"
                        aria-label={`View details for deal ${deal.dealId ?? deal.recordId}`}
                        onClick={() => onShowDetails(deal)}
                    >
                        <Eye className="h-4 w-4" />
                    </Button>
                    {deal.relatedSupplier && (
                        <Button
                            variant="ghost"
                            size="sm"
                            asChild
                            className="p-1.5"
                            title="Open supplier details"
                        >
                            <Link
                                to="/suppliers/$recordId"
                                params={{ recordId: deal.relatedSupplier.toString() }}
                                aria-label="Open supplier details"
                            >
                                <ExternalLink className="h-4 w-4" />
                            </Link>
                        </Button>
                    )}
                </div>
            </TableCell>

            <TableCell className="font-mono text-xs text-ink-900 relative">
                <div className="flex items-center gap-2">
                    <span>
                        {deal.dealId ?? deal.recordId}
                    </span>
                    {isNew && (
                        <span className="flex h-4 w-4 items-center justify-center rounded-full bg-brand-500 text-white text-[0.55rem] font-bold" title="New since last visit">
                            NEW
                        </span>
                    )}
                </div>
            </TableCell>

            {/* Material */}
            <TableCell className="text-ink-700">{deal.materialType ?? '—'}</TableCell>

            {/* Supplier */}
            <TableCell className="font-medium text-ink-900">
                <span className="block">{deal.supplierAccount ?? '—'}</span>
                {deal.relatedSupplier && (
                    <span className="mt-0.5 inline-flex items-center gap-1 text-xs text-muted-foreground font-mono">
                        Record #{deal.relatedSupplier}
                    </span>
                )}
            </TableCell>

            {/* Quantity & Measurement */}
            <TableCell className="text-right font-mono text-sm">
                {deal.quantity != null && deal.measurement
                    ? `${deal.quantity.toLocaleString()} ${deal.measurement}`
                    : deal.quantity != null
                        ? deal.quantity.toLocaleString()
                        : '—'}
            </TableCell>

            {/* Preparation */}
            <TableCell className="text-xs text-muted-foreground">{deal.preparation ?? '—'}</TableCell>

            {/* Availability */}
            <TableCell className="text-xs text-muted-foreground">{deal.availability ?? '—'}</TableCell>

            {/* Target Price */}
            <TableCell className="text-right font-medium text-ink-900 font-mono text-sm">
                {deal.targetPrice != null ? formatCurrency(deal.targetPrice) : '—'}
            </TableCell>

            {/* Status */}
            <TableCell>
                <Badge variant={STATUS_VARIANT[deal.status ?? ''] ?? 'outline'}>
                    {deal.status ?? '—'}
                </Badge>
            </TableCell>

            {/* Agent Status */}
            <TableCell className="text-xs text-muted-foreground">{deal.agentStatus ?? '—'}</TableCell>

            {/* Date Created */}
            <TableCell className="text-xs text-muted-foreground">
                {deal.dateCreated ? formatDate(deal.dateCreated.split('T')[0]) : '—'}
            </TableCell>
        </TableRow>
    )
}

export function DealPipelineTable({
    data,
    isLoading,
    params,
    onParamsChange,
}: DealPipelineTableProps) {
    const [lastVisit] = useState<string | null>(getDealsLastVisit)
    const [selectedDeal, setSelectedDeal] = useState<DealListItem | null>(null)
    const hasLoadedData = useRef(false)

    const handleSort = (field: string) => {
        const newSortDir = params.sortBy === field && params.sortDir === 'asc' ? 'desc' : 'asc'
        onParamsChange({ ...params, sortBy: field, sortDir: newSortDir, skip: 0 })
    }

    const handlePageChange = (page: number) => {
        const top = params.top ?? 50
        onParamsChange({ ...params, skip: (page - 1) * top })
    }

    useEffect(() => {
        if (!isLoading && data) {
            hasLoadedData.current = true
        }
    }, [isLoading, data])

    useEffect(() => () => {
        if (hasLoadedData.current) {
            setDealsLastVisit()
        }
    }, [])

    if (isLoading) {
        return (
            <div className="overflow-x-auto">
                <Table>
                    <TableHeader>
                        <TableRow>
                            <TableHead className="w-20 text-center">Actions</TableHead>
                            <TableHead className="text-xs font-semibold uppercase tracking-wide text-muted-foreground w-32">Deal ID</TableHead>
                            <TableHead className="text-xs font-semibold uppercase tracking-wide text-muted-foreground min-w-[140px]">Material</TableHead>
                            <TableHead className="text-xs font-semibold uppercase tracking-wide text-muted-foreground min-w-[160px]">Supplier</TableHead>
                            <TableHead className="text-xs font-semibold uppercase tracking-wide text-muted-foreground min-w-[120px] text-right">Qty</TableHead>
                            <TableHead className="text-xs font-semibold uppercase tracking-wide text-muted-foreground min-w-[100px]">Prep</TableHead>
                            <TableHead className="text-xs font-semibold uppercase tracking-wide text-muted-foreground min-w-[100px]">Availability</TableHead>
                            <TableHead className="text-xs font-semibold uppercase tracking-wide text-muted-foreground min-w-[120px] text-right">Target Price</TableHead>
                            <TableHead className="text-xs font-semibold uppercase tracking-wide text-muted-foreground min-w-[140px]">Status</TableHead>
                            <TableHead className="text-xs font-semibold uppercase tracking-wide text-muted-foreground min-w-[120px]">Agent Status</TableHead>
                            <TableHead className="text-xs font-semibold uppercase tracking-wide text-muted-foreground min-w-[100px]">Date Created</TableHead>
                        </TableRow>
                    </TableHeader>
                    <TableBody>
                        {[...Array(5)].map((_, i) => (
                            <TableRow key={i}>
                                {[...Array(11)].map((_, cellIndex) => (
                                    <TableCell key={cellIndex}><div className="h-4 w-24 animate-pulse bg-muted" /></TableCell>
                                ))}
                            </TableRow>
                        ))}
                    </TableBody>
                </Table>
            </div>
        )
    }

    if (!data || data.items.length === 0) {
        return (
            <div className="text-center py-12 text-muted-foreground">
                <p className="text-sm">No deal opportunities found.</p>
                {data?.totalRecords && data.totalRecords > 0 && (
                    <p className="text-xs mt-1">
                        {data.totalRecords} total deals, 0 match current filters.
                    </p>
                )}
            </div>
        )
    }

    const deals = data.items
    const totalRecords = data.totalRecords
    const top = params.top ?? 50
    const skip = params.skip ?? 0
    const currentPage = Math.floor(skip / top) + 1
    const totalPages = Math.ceil(totalRecords / top)
    const hasPrev = currentPage > 1
    const hasNext = currentPage < totalPages

    return (
        <div className="space-y-4">
            {/* Results info */}
            <div className="flex items-start justify-between text-sm text-muted-foreground">
                <span>
                    Showing {Math.min(skip + 1, totalRecords)} to {Math.min(skip + top, totalRecords)} of {totalRecords} deals
                </span>
            </div>

            {/* Table */}
            <div className="rounded-xl border border-border bg-card overflow-x-auto">
                <Table>
                    <TableHeader>
                        <TableRow>
                            <TableHead className="w-20 text-center">Actions</TableHead>
                            <SortableHeader column={SORT_FIELDS[2]} sortBy={params.sortBy} sortDir={params.sortDir} onSort={handleSort} />
                            <TableHead className="text-xs font-semibold uppercase tracking-wide text-muted-foreground min-w-[140px]">Material</TableHead>
                            <TableHead className="text-xs font-semibold uppercase tracking-wide text-muted-foreground min-w-[160px]">Supplier</TableHead>
                            <TableHead className="text-xs font-semibold uppercase tracking-wide text-muted-foreground min-w-[120px] text-right">Qty</TableHead>
                            <TableHead className="text-xs font-semibold uppercase tracking-wide text-muted-foreground min-w-[100px]">Prep</TableHead>
                            <TableHead className="text-xs font-semibold uppercase tracking-wide text-muted-foreground min-w-[100px]">Availability</TableHead>
                            <SortableHeader column={SORT_FIELDS[4]} sortBy={params.sortBy} sortDir={params.sortDir} onSort={handleSort} />
                            <SortableHeader column={SORT_FIELDS[3]} sortBy={params.sortBy} sortDir={params.sortDir} onSort={handleSort} />
                            <TableHead className="text-xs font-semibold uppercase tracking-wide text-muted-foreground min-w-[120px]">Agent Status</TableHead>
                            <SortableHeader column={SORT_FIELDS[0]} sortBy={params.sortBy} sortDir={params.sortDir} onSort={handleSort} />
                        </TableRow>
                    </TableHeader>
                    <TableBody>
                        {deals.map(deal => (
                            <DealPipelineRow
                                key={deal.recordId}
                                deal={deal}
                                lastVisit={lastVisit}
                                onShowDetails={setSelectedDeal}
                            />
                        ))}
                    </TableBody>
                </Table>
            </div>

            {/* Pagination */}
            {totalPages > 1 && (
                <div className="flex flex-wrap items-center justify-center gap-2">
                    <Button
                        variant="outline"
                        size="sm"
                        onClick={() => handlePageChange(currentPage - 1)}
                        disabled={!hasPrev || isLoading}
                    >
                        <ChevronDown className="h-4 w-4" />
                        Previous
                    </Button>
                    <span className="text-sm text-muted-foreground">
                        Page {currentPage} of {totalPages}
                    </span>
                    <Button
                        variant="outline"
                        size="sm"
                        onClick={() => handlePageChange(currentPage + 1)}
                        disabled={!hasNext || isLoading}
                    >
                        Next
                        <ChevronUp className="h-4 w-4" />
                    </Button>
                </div>
            )}
            <DealDetailsDialog
                deal={selectedDeal}
                onOpenChange={(open) => {
                    if (!open) setSelectedDeal(null)
                }}
            />
        </div>
    )
}