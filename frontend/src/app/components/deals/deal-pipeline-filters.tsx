'use client'

import { useState, useCallback } from 'react'
import { X, Search, SlidersHorizontal } from 'lucide-react'

import { Button } from '../ui/button'
import { Input } from '../ui/input'
import {
    Select,
    SelectContent,
    SelectItem,
    SelectTrigger,
    SelectValue,
} from '../ui/select'
import {
    Dialog,
    DialogContent,
    DialogHeader,
    DialogTitle,
    DialogDescription,
} from '../ui/dialog'
import { Badge } from '../ui/badge'
import { Label } from '../ui/label'
import type { DealListParams } from '../../lib/supplier-api'

interface DealPipelineFiltersProps {
    params: DealListParams
    onChange: (params: DealListParams) => void
    onReset: () => void
}

const SORT_FIELDS = [
    { value: 'DateCreated', label: 'Date Created' },
    { value: 'RecordId', label: 'Record ID' },
    { value: 'DealId', label: 'Deal ID' },
    { value: 'Status', label: 'Status' },
    { value: 'TargetPrice', label: 'Target Price' },
    { value: 'SupplierAccount', label: 'Supplier' },
] as const

const STATUS_OPTIONS = [
    { value: '', label: 'All statuses' },
    { value: 'Deal Uploaded', label: 'Deal Uploaded' },
    { value: 'Assigned to AM', label: 'Assigned to AM' },
    { value: 'Deal Qualified', label: 'Deal Qualified' },
    { value: 'Need Freight and Price', label: 'Need Freight and Price' },
    { value: 'Need Price and Need Freight', label: 'Need Price and Need Freight' },
    { value: 'Need Price', label: 'Need Price' },
    { value: 'Need Freight', label: 'Need Freight' },
] as const

function DateRangePicker({
    label,
    min,
    max,
    valueFrom,
    valueTo,
    onChangeFrom,
    onChangeTo,
}: {
    label: string
    min?: string
    max?: string
    valueFrom: string | undefined
    valueTo: string | undefined
    onChangeFrom: (value: string | undefined) => void
    onChangeTo: (value: string | undefined) => void
}) {
    return (
        <div className="space-y-1.5">
            <Label className="text-xs font-medium text-muted-foreground">{label}</Label>
            <div className="flex items-center gap-2">
                <Input
                    type="date"
                    value={valueFrom ?? ''}
                    onChange={e => onChangeFrom(e.target.value || undefined)}
                    min={min}
                    max={valueTo}
                    className="w-full"
                />
                <span className="text-muted-foreground">to</span>
                <Input
                    type="date"
                    value={valueTo ?? ''}
                    onChange={e => onChangeTo(e.target.value || undefined)}
                    min={valueFrom}
                    max={max}
                    className="w-full"
                />
            </div>
        </div>
    )
}

export function DealPipelineFilters({
    params,
    onChange,
    onReset,
}: DealPipelineFiltersProps) {
    const [mobileOpen, setMobileOpen] = useState(false)

    const handleChange = useCallback((updates: Partial<DealListParams>) => {
        onChange({ ...params, ...updates, skip: 0 })
    }, [params, onChange])

    const hasActiveFilters = Boolean(
        params.search ||
        params.status?.length ||
        params.supplierId ||
        params.dateFrom ||
        params.dateTo ||
        params.sortBy !== 'DateCreated' ||
        params.sortDir !== 'desc'
    )

    const filterSections = (
        <div className="space-y-4">
            <div className="space-y-1.5">
                <Label className="text-xs font-medium text-muted-foreground">Search</Label>
                <div className="relative">
                    <Search className="absolute left-2 top-1/2 -translate-y-1/2 h-4 w-4 text-muted-foreground" />
                    <Input
                        placeholder="Search deals by ID, material, supplier..."
                        value={params.search ?? ''}
                        onChange={e => handleChange({ search: e.target.value || undefined })}
                        className="pl-8"
                    />
                </div>
            </div>

            <div className="space-y-1.5">
                <Label className="text-xs font-medium text-muted-foreground">Status</Label>
                <Select
                    value={params.status?.[0] ?? ''}
                    onValueChange={v => handleChange({ status: v ? [v] : undefined })}
                >
                    <SelectTrigger className="h-9">
                        <SelectValue placeholder="All statuses" />
                    </SelectTrigger>
                    <SelectContent>
                        {STATUS_OPTIONS.map(opt => (
                            <SelectItem key={opt.value} value={opt.value}>{opt.label}</SelectItem>
                        ))}
                    </SelectContent>
                </Select>
            </div>

            <div className="space-y-1.5">
                <Label className="text-xs font-medium text-muted-foreground">Supplier ID</Label>
                <Input
                    type="number"
                    placeholder="Supplier Record ID..."
                    value={params.supplierId ?? ''}
                    onChange={e => {
                        const v = parseInt(e.target.value)
                        handleChange({ supplierId: isNaN(v) ? undefined : v })
                    }}
                    className="w-full"
                    min={1}
                />
            </div>

            <DateRangePicker
                label="Date Created"
                min="2020-01-01"
                max={new Date().toISOString().split('T')[0]}
                valueFrom={params.dateFrom}
                valueTo={params.dateTo}
                onChangeFrom={v => handleChange({ dateFrom: v })}
                onChangeTo={v => handleChange({ dateTo: v })}
            />

            <hr className="border-border" />

            <div className="space-y-1.5">
                <Label className="text-xs font-medium text-muted-foreground">Sort By</Label>
                <Select
                    value={params.sortBy ?? 'DateCreated'}
                    onValueChange={v => handleChange({ sortBy: v })}
                >
                    <SelectTrigger className="h-9">
                        <SelectValue placeholder="Date Created" />
                    </SelectTrigger>
                    <SelectContent>
                        {SORT_FIELDS.map(field => (
                            <SelectItem key={field.value} value={field.value}>{field.label}</SelectItem>
                        ))}
                    </SelectContent>
                </Select>
            </div>

            <div className="space-y-1.5">
                <Label className="text-xs font-medium text-muted-foreground">Sort Direction</Label>
                <Select
                    value={params.sortDir ?? 'desc'}
                    onValueChange={v => handleChange({ sortDir: v as 'asc' | 'desc' })}
                >
                    <SelectTrigger className="h-9">
                        <SelectValue placeholder="Descending" />
                    </SelectTrigger>
                    <SelectContent>
                        <SelectItem value="asc">Ascending</SelectItem>
                        <SelectItem value="desc">Descending</SelectItem>
                    </SelectContent>
                </Select>
            </div>

            <div className="space-y-1.5">
                <Label className="text-xs font-medium text-muted-foreground">Page Size</Label>
                <Select
                    value={String(params.top ?? 50)}
                    onValueChange={v => handleChange({ top: parseInt(v) })}
                >
                    <SelectTrigger className="h-9 w-32">
                        <SelectValue />
                    </SelectTrigger>
                    <SelectContent>
                        <SelectItem value="25">25</SelectItem>
                        <SelectItem value="50">50</SelectItem>
                        <SelectItem value="100">100</SelectItem>
                        <SelectItem value="200">200</SelectItem>
                    </SelectContent>
                </Select>
            </div>
        </div>
    )

    return (
        <>
            <div className="sm:hidden">
                <Button
                    variant="outline"
                    size="sm"
                    className="w-full justify-between"
                    onClick={() => setMobileOpen(true)}
                >
                    <span className="flex items-center gap-2">
                        <SlidersHorizontal className="h-4 w-4" />
                        Filters
                    </span>
                    {hasActiveFilters && (
                        <Badge variant="outline">{[
                            params.search,
                            params.status?.length,
                            params.supplierId,
                            params.dateFrom,
                            params.dateTo,
                            params.sortBy !== 'DateCreated',
                            params.sortDir !== 'desc',
                        ].filter(Boolean).length}</Badge>
                    )}
                </Button>
                <Dialog open={mobileOpen} onOpenChange={setMobileOpen}>
                    <DialogContent
                        className="max-h-[90vh] w-[calc(100%-2rem)] max-w-sm overflow-y-auto sm:hidden"
                        overlayClassName="sm:hidden"
                    >
                        <DialogHeader>
                            <DialogTitle>Filters</DialogTitle>
                            <DialogDescription>
                                Filter and sort deal opportunities. Changes apply immediately.
                            </DialogDescription>
                        </DialogHeader>
                        <div className="py-4">
                            {filterSections}
                            <div className="flex gap-2 pt-4 border-t">
                                <Button variant="outline" className="flex-1" onClick={onReset}>
                                    <X className="h-4 w-4 mr-2" />
                                    Reset
                                </Button>
                                <Button className="flex-1" onClick={() => setMobileOpen(false)}>
                                    Apply
                                </Button>
                            </div>
                        </div>
                    </DialogContent>
                </Dialog>
            </div>
            <div className="hidden flex-col gap-4 sm:flex">
                {filterSections}
                {hasActiveFilters && (
                    <Button variant="ghost" size="sm" onClick={onReset} className="justify-start">
                        <X className="h-4 w-4 mr-1" />
                        Clear all filters
                    </Button>
                )}
            </div>
        </>
    )
}