'use client'

import { useState } from 'react'
import { ChevronDown, ChevronRight, ChevronUp } from 'lucide-react'

import { formatCurrency, formatNumber } from '../../lib/supplier-format'
import {
    Table,
    TableBody,
    TableCell,
    TableHead,
    TableHeader,
    TableRow,
} from '../ui/table'
import { Button } from '../ui/button'
import type { ConsumerDistance, ConsumerDistancesResponse } from '../../lib/supplier-api'

interface ConsumerDistancesTableProps {
    data: ConsumerDistancesResponse | undefined
    isLoading: boolean
    sortBy: string
    sortDir: 'asc' | 'desc'
    onSort: (field: string) => void
    onPageChange: (page: number) => void
}

interface ColumnDef {
    key: string
    label: string
    sortable: boolean
}

const COLUMNS: ColumnDef[] = [
    { key: 'consumerAccount', label: 'Consumer', sortable: true },
    { key: 'city', label: 'City', sortable: true },
    { key: 'state', label: 'State', sortable: true },
    { key: 'haversineMiles', label: 'Haversine (mi)', sortable: true },
    { key: 'distanceMiles', label: 'Road (mi)', sortable: true },
    { key: 'material', label: 'Material', sortable: true },
    { key: 'buyPrice', label: 'Buy Price', sortable: true },
    { key: 'uom', label: 'UOM', sortable: true },
    { key: 'effectiveDate', label: 'Effective Date', sortable: true },
    { key: 'po', label: 'PO', sortable: true },
]

function SortableHeader({ column, sortBy, sortDir, onSort }: {
    column: ColumnDef
    sortBy: string
    sortDir: 'asc' | 'desc'
    onSort: (field: string) => void
}) {
    if (!column.sortable) {
        return <TableHead className="text-xs font-semibold uppercase tracking-wide text-muted-foreground">{column.label}</TableHead>
    }

    const isActive = sortBy === column.key
    return (
        <TableHead className="cursor-pointer select-none">
            <button
                onClick={() => onSort(column.key)}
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

function PriceHistoryRow({ prices }: { prices: ConsumerDistance['prices'] }) {
    if (prices.length === 0) return null

    return (
        <TableRow className="bg-muted/30">
            <TableCell colSpan={COLUMNS.length} className="px-4 py-2">
                <div className="ml-4 border-l-2 border-border pl-3 space-y-1">
                    <p className="text-xs font-medium uppercase tracking-wide text-muted-foreground">Price History (newest first)</p>
                    <div className="grid grid-cols-1 sm:grid-cols-4 gap-2 text-xs">
                        {prices.map((price, index) => (
                            <div key={index} className="flex flex-col gap-0.5 p-2 bg-background rounded border">
                                <span className="text-muted-foreground">Price #{index + 1}</span>
                                <div className="grid grid-cols-2 gap-1 text-[0.65rem]">
                                    <span className="text-muted-foreground">Buy Price</span>
                                    <span className="font-medium">{formatCurrency(price.buyPrice)}</span>
                                    <span className="text-muted-foreground">UOM</span>
                                    <span className="font-medium">{price.uom ?? '—'}</span>
                                    <span className="text-muted-foreground">Effective</span>
                                    <span className="font-medium">{price.effectiveDate ?? '—'}</span>
                                    <span className="text-muted-foreground">PO</span>
                                    <span className="font-medium">{price.po ?? '—'}</span>
                                </div>
                            </div>
                        ))}
                    </div>
                </div>
            </TableCell>
        </TableRow>
    )
}

function ConsumerDistanceRow({
    item,
    expanded,
    onToggleExpand,
}: {
    item: ConsumerDistance
    expanded: boolean
    onToggleExpand: () => void
}) {
    return (
        <>
            <TableRow className={expanded ? 'bg-muted/30' : 'hover:bg-muted/50'}>
                <TableCell className="font-medium text-ink-900">
                    <button
                        onClick={e => { e.stopPropagation(); onToggleExpand() }}
                        className="flex items-center gap-1"
                    >
                        {expanded ? <ChevronDown className="h-4 w-4" /> : <ChevronRight className="h-4 w-4" />}
                        {item.consumerAccount ?? '—'}
                    </button>
                </TableCell>
                <TableCell>{item.city ?? '—'}</TableCell>
                <TableCell>{item.state ?? '—'}</TableCell>
                <TableCell className="text-right font-mono text-sm">
                    {item.haversineMiles !== null ? formatNumber(item.haversineMiles) : '—'}
                </TableCell>
                <TableCell className="text-right font-mono text-sm">
                    {item.distanceMiles !== null ? formatNumber(item.distanceMiles) : '—'}
                </TableCell>
                <TableCell>{item.material ?? '—'}</TableCell>
                <TableCell className="text-right font-mono text-sm">
                    {item.buyPrice !== null ? formatCurrency(item.buyPrice) : '—'}
                </TableCell>
                <TableCell>{item.uom ?? '—'}</TableCell>
                <TableCell>{item.effectiveDate ?? '—'}</TableCell>
                <TableCell>{item.po ?? '—'}</TableCell>
            </TableRow>
            {expanded && <PriceHistoryRow prices={item.prices} />}
        </>
    )
}

export function ConsumerDistancesTable({
    data,
    isLoading,
    sortBy,
    sortDir,
    onSort,
    onPageChange,
}: ConsumerDistancesTableProps) {
    const [expandedRows, setExpandedRows] = useState<Set<number>>(new Set())

    const toggleExpand = (distanceRecordId: number) => {
        setExpandedRows(prev => {
            const next = new Set(prev)
            if (next.has(distanceRecordId)) next.delete(distanceRecordId)
            else next.add(distanceRecordId)
            return next
        })
    }

    if (isLoading) {
        return (
            <div className="overflow-x-auto">
                <Table>
                    <TableHeader>
                        <TableRow>
                            {COLUMNS.map(col => (
                                <TableHead key={col.key} className="text-xs font-semibold uppercase tracking-wide text-muted-foreground">
                                    {col.label}
                                </TableHead>
                            ))}
                        </TableRow>
                    </TableHeader>
                    <TableBody>
                        {[...Array(5)].map((_, i) => (
                            <TableRow key={i}>
                                {COLUMNS.map(() => (
                                    <TableCell key={Math.random()}><div className="h-4 w-24 animate-pulse bg-muted" /></TableCell>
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
                <p className="text-sm">No consumers found matching your filters.</p>
                {data?.totalConsumers && data.totalConsumers > 0 && (
                    <p className="text-xs mt-1">
                        {data.totalConsumers} total consumers in radius, {data.filteredCount} match filters.
                    </p>
                )}
            </div>
        )
    }

    return (
        <div className="space-y-4">
            <div className="flex items-start justify-between text-sm text-muted-foreground">
                <span>
                    Showing {((data.page - 1) * data.pageSize) + 1} to {Math.min(data.page * data.pageSize, data.filteredCount)} of {data.filteredCount} consumers
                    {data.totalConsumers !== data.filteredCount && (
                        <span className="ml-2">({data.totalConsumers} total in radius)</span>
                    )}
                </span>
            </div>

            <div className="space-y-3 md:hidden">
                {data.items.map(item => (
                    <div key={item.distanceRecordId} className="rounded-lg border border-border bg-card p-3">
                        <button
                            type="button"
                            onClick={() => toggleExpand(item.distanceRecordId)}
                            className="flex w-full items-start justify-between gap-3 text-left"
                        >
                            <div className="min-w-0">
                                <p className="font-medium text-ink-900">{item.consumerAccount ?? '—'}</p>
                                <p className="mt-0.5 text-xs text-muted-foreground">
                                    {[item.city, item.state].filter(Boolean).join(', ') || 'Location unavailable'}
                                </p>
                            </div>
                            {expandedRows.has(item.distanceRecordId)
                                ? <ChevronDown className="h-4 w-4 shrink-0" />
                                : <ChevronRight className="h-4 w-4 shrink-0" />}
                        </button>
                        <dl className="mt-3 grid grid-cols-2 gap-x-3 gap-y-2 text-xs">
                            <div>
                                <dt className="text-muted-foreground">Haversine</dt>
                                <dd className="mt-0.5 font-medium">{item.haversineMiles !== null ? `${formatNumber(item.haversineMiles)} mi` : '—'}</dd>
                            </div>
                            <div>
                                <dt className="text-muted-foreground">Road</dt>
                                <dd className="mt-0.5 font-medium">{item.distanceMiles !== null ? `${formatNumber(item.distanceMiles)} mi` : '—'}</dd>
                            </div>
                            <div>
                                <dt className="text-muted-foreground">Material</dt>
                                <dd className="mt-0.5 font-medium">{item.material ?? '—'}</dd>
                            </div>
                            <div>
                                <dt className="text-muted-foreground">Buy Price</dt>
                                <dd className="mt-0.5 font-medium">{item.buyPrice !== null ? formatCurrency(item.buyPrice) : '—'}</dd>
                            </div>
                        </dl>
                        {expandedRows.has(item.distanceRecordId) && item.prices.length > 0 && (
                            <div className="mt-3 border-t border-border pt-3">
                                <p className="text-xs font-medium uppercase tracking-wide text-muted-foreground">Price History</p>
                                <div className="mt-2 space-y-2">
                                    {item.prices.map((price, index) => (
                                        <div key={index} className="grid grid-cols-2 gap-1 rounded border bg-muted/30 p-2 text-xs">
                                            <span className="text-muted-foreground">Buy Price</span>
                                            <span className="font-medium">{formatCurrency(price.buyPrice)}</span>
                                            <span className="text-muted-foreground">UOM</span>
                                            <span>{price.uom ?? '—'}</span>
                                            <span className="text-muted-foreground">Effective</span>
                                            <span>{price.effectiveDate ?? '—'}</span>
                                            <span className="text-muted-foreground">PO</span>
                                            <span>{price.po ?? '—'}</span>
                                        </div>
                                    ))}
                                </div>
                            </div>
                        )}
                    </div>
                ))}
            </div>

            <div className="hidden overflow-x-auto md:block">
                <Table>
                    <TableHeader>
                        <TableRow>
                            {COLUMNS.map(col => (
                                <SortableHeader
                                    key={col.key}
                                    column={col}
                                    sortBy={sortBy}
                                    sortDir={sortDir}
                                    onSort={onSort}
                                />
                            ))}
                        </TableRow>
                    </TableHeader>
                    <TableBody>
                        {data.items.map(item => (
                            <ConsumerDistanceRow
                                key={item.distanceRecordId}
                                item={item}
                                expanded={expandedRows.has(item.distanceRecordId)}
                                onToggleExpand={() => toggleExpand(item.distanceRecordId)}
                            />
                        ))}
                    </TableBody>
                </Table>
            </div>

            {data.page > 1 || data.page * data.pageSize < data.filteredCount ? (
                <div className="flex flex-wrap items-center justify-center gap-2">
                    <Button
                        variant="outline"
                        size="sm"
                        onClick={() => onPageChange(data.page - 1)}
                        disabled={data.page <= 1}
                    >
                        Previous
                    </Button>
                    <span className="text-sm text-muted-foreground">
                        Page {data.page} of {Math.ceil(data.filteredCount / data.pageSize)}
                    </span>
                    <Button
                        variant="outline"
                        size="sm"
                        onClick={() => onPageChange(data.page + 1)}
                        disabled={data.page * data.pageSize >= data.filteredCount}
                    >
                        Next
                    </Button>
                </div>
            ) : null}
        </div>
    )
}