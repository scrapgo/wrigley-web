'use client'

import { useState, useCallback } from 'react'
import { X, ChevronDown, ChevronUp, Search, SlidersHorizontal } from 'lucide-react'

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
    Checkbox,
} from '../ui/checkbox'
import {
    Dialog,
    DialogContent,
    DialogHeader,
    DialogTitle,
    DialogDescription,
} from '../ui/dialog'
import { Badge } from '../ui/badge'
import { Label } from '../ui/label'
import type { ConsumerDistancesParams, ConsumerDistanceFilterOptions, RadiusBasis } from '../../lib/supplier-api'

interface ConsumerDistancesFiltersProps {
    params: ConsumerDistancesParams
    filterOptions: ConsumerDistanceFilterOptions | undefined
    onChange: (params: ConsumerDistancesParams) => void
    onReset: () => void
    isMobile?: boolean
}

const SORT_FIELDS = [
    { value: 'haversineMiles', label: 'Haversine Miles' },
    { value: 'distanceMiles', label: 'Road Miles' },
    { value: 'buyPrice', label: 'Buy Price' },
    { value: 'consumerAccount', label: 'Consumer' },
    { value: 'city', label: 'City' },
    { value: 'state', label: 'State' },
    { value: 'material', label: 'Material' },
    { value: 'effectiveDate', label: 'Effective Date' },
    { value: 'po', label: 'PO' },
] as const

const RADIUS_BASIS_OPTIONS: { value: RadiusBasis; label: string }[] = [
    { value: 'haversine', label: 'Straight-line (Haversine)' },
    { value: 'route', label: 'Road Miles (Route)' },
]

function MultiSelect({
    label,
    options,
    value,
    onChange,
    placeholder = 'Select...',
}: {
    label: string
    options: string[]
    value: string | undefined
    onChange: (value: string | undefined) => void
    placeholder?: string
}) {
    const [open, setOpen] = useState(false)
    const selected = value?.split(',').map(s => s.trim()).filter(Boolean) ?? []

    const toggle = (option: string) => {
        const next = selected.includes(option)
            ? selected.filter(o => o !== option)
            : [...selected, option]
        onChange(next.length > 0 ? next.join(',') : undefined)
    }

    return (
        <div className="space-y-1.5">
            <Label className="text-xs font-medium text-muted-foreground">{label}</Label>
            <div className="relative">
                <Button
                    variant="outline"
                    size="sm"
                    className="w-full justify-between text-left h-9 px-2"
                    onClick={() => setOpen(!open)}
                >
                    <span className="truncate flex-1">
                        {selected.length > 0
                            ? selected.map(s => <Badge key={s} variant="outline" className="mr-1 mb-1">{s}</Badge>)
                            : <span className="text-muted-foreground">{placeholder}</span>}
                    </span>
                    {open ? <ChevronUp className="h-4 w-4" /> : <ChevronDown className="h-4 w-4" />}
                </Button>
                {open && (
                    <div className="absolute z-10 top-full left-0 right-0 mt-1 bg-popover border border-border rounded-md shadow-lg max-h-48 overflow-auto">
                        {options.map(option => (
                            <label
                                key={option}
                                className="flex items-center gap-2 px-3 py-2 hover:bg-accent cursor-pointer"
                            >
                                <Checkbox
                                    checked={selected.includes(option)}
                                    onCheckedChange={() => toggle(option)}
                                />
                                <span className="text-sm">{option}</span>
                            </label>
                        ))}
                    </div>
                )}
            </div>
        </div>
    )
}

function RangeInputs({
    label,
    min,
    max,
    valueMin,
    valueMax,
    onChangeMin,
    onChangeMax,
    step = 1,
    unit = '',
    disabled = false,
}: {
    label: string
    min: number
    max: number
    valueMin: number | undefined
    valueMax: number | undefined
    onChangeMin: (value: number | undefined) => void
    onChangeMax: (value: number | undefined) => void
    step?: number
    unit?: string
    disabled?: boolean
}) {
    const localMin = valueMin ?? min
    const localMax = valueMax ?? max

    const handleMinChange = (e: React.ChangeEvent<HTMLInputElement>) => {
        const v = parseFloat(e.target.value)
        if (!isNaN(v)) {
            const clamped = Math.max(min, Math.min(localMax, v))
            onChangeMin(clamped === min ? undefined : clamped)
        }
    }
    const handleMaxChange = (e: React.ChangeEvent<HTMLInputElement>) => {
        const v = parseFloat(e.target.value)
        if (!isNaN(v)) {
            const clamped = Math.max(localMin, Math.min(max, v))
            onChangeMax(clamped === max ? undefined : clamped)
        }
    }

    return (
        <div className="space-y-1.5" style={{ opacity: disabled ? 0.5 : 1 }}>
            <Label className="text-xs font-medium text-muted-foreground">{label}</Label>
            <div className="flex items-center gap-2 text-xs text-muted-foreground">
                <Input
                    type="number"
                    value={localMin}
                    onChange={handleMinChange}
                    min={min}
                    max={localMax}
                    step={step}
                    className="w-20"
                    disabled={disabled}
                />
                <span>{unit}</span>
            </div>
            <input
                type="range"
                min={min}
                max={max}
                step={step}
                value={localMin}
                onChange={e => {
                    const v = parseFloat(e.target.value)
                    onChangeMin(v === min ? undefined : v)
                }}
                disabled={disabled}
                className="w-full h-2 bg-muted accent-brand-600"
            />
            <div className="flex items-center gap-2 text-xs text-muted-foreground justify-end">
                <span>{unit}</span>
                <Input
                    type="number"
                    value={localMax}
                    onChange={handleMaxChange}
                    min={localMin}
                    max={max}
                    step={step}
                    className="w-20"
                    disabled={disabled}
                />
            </div>
            <input
                type="range"
                min={min}
                max={max}
                step={step}
                value={localMax}
                onChange={e => {
                    const v = parseFloat(e.target.value)
                    onChangeMax(v === max ? undefined : v)
                }}
                disabled={disabled}
                className="w-full h-2 bg-muted accent-brand-600"
            />
        </div>
    )
}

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

export function ConsumerDistancesFilters({
    params,
    filterOptions,
    onChange,
    onReset,
    isMobile = false,
}: ConsumerDistancesFiltersProps) {
    const [mobileOpen, setMobileOpen] = useState(false)

    const handleChange = useCallback((updates: Partial<ConsumerDistancesParams>) => {
        onChange({ ...params, ...updates, page: 1 })
    }, [params, onChange])

    const hasActiveFilters = Boolean(
        params.search ||
        params.consumer ||
        params.city ||
        params.state ||
        params.minHaversine !== undefined ||
        params.maxHaversine !== undefined ||
        params.minDistance !== undefined ||
        params.maxDistance !== undefined ||
        params.material ||
        params.minBuyPrice !== undefined ||
        params.maxBuyPrice !== undefined ||
        params.uom ||
        params.effectiveFrom ||
        params.effectiveTo ||
        params.po ||
        params.hasPrice !== undefined ||
        params.sortBy !== 'haversineMiles' ||
        params.sortDir !== 'asc' ||
        params.radius !== 500 ||
        params.radiusBasis !== 'haversine'
    )

    const filterSections = (
        <div className="space-y-4">
            <div className="space-y-1.5">
                <Label className="text-xs font-medium text-muted-foreground">Search</Label>
                <div className="relative">
                    <Search className="absolute left-2 top-1/2 -translate-y-1/2 h-4 w-4 text-muted-foreground" />
                    <Input
                        placeholder="Search all columns..."
                        value={params.search ?? ''}
                        onChange={e => handleChange({ search: e.target.value || undefined })}
                        className="pl-8"
                    />
                </div>
            </div>

            <MultiSelect
                label="State"
                options={filterOptions?.states ?? []}
                value={params.state}
                onChange={v => handleChange({ state: v })}
            />

            <MultiSelect
                label="City"
                options={filterOptions?.cities ?? []}
                value={params.city}
                onChange={v => handleChange({ city: v })}
            />

            <div className="space-y-1.5">
                <Label className="text-xs font-medium text-muted-foreground">Consumer contains</Label>
                <Input
                    placeholder="Consumer name..."
                    value={params.consumer ?? ''}
                    onChange={e => handleChange({ consumer: e.target.value || undefined })}
                />
            </div>

            <div className="space-y-1.5">
                <Label className="text-xs font-medium text-muted-foreground">Material contains</Label>
                <Input
                    placeholder="Material..."
                    value={params.material ?? ''}
                    onChange={e => handleChange({ material: e.target.value || undefined })}
                />
            </div>

            <MultiSelect
                label="UOM"
                options={filterOptions?.uoms ?? []}
                value={params.uom}
                onChange={v => handleChange({ uom: v })}
            />

            <MultiSelect
                label="PO"
                options={filterOptions?.pos ?? []}
                value={params.po}
                onChange={v => handleChange({ po: v })}
            />

            <hr className="border-border" />

            {filterOptions?.haversineMiles && (
                <RangeInputs
                    label="Haversine Miles"
                    min={Math.floor(filterOptions.haversineMiles.min)}
                    max={Math.ceil(filterOptions.haversineMiles.max)}
                    valueMin={params.minHaversine}
                    valueMax={params.maxHaversine}
                    onChangeMin={v => handleChange({ minHaversine: v })}
                    onChangeMax={v => handleChange({ maxHaversine: v })}
                    step={0.1}
                    unit="mi"
                />
            )}

            {filterOptions?.distanceMiles && (
                <RangeInputs
                    label="Road Miles"
                    min={Math.floor(filterOptions.distanceMiles.min)}
                    max={Math.ceil(filterOptions.distanceMiles.max)}
                    valueMin={params.minDistance}
                    valueMax={params.maxDistance}
                    onChangeMin={v => handleChange({ minDistance: v })}
                    onChangeMax={v => handleChange({ maxDistance: v })}
                    step={0.1}
                    unit="mi"
                />
            )}

            {filterOptions?.buyPrice && (
                <RangeInputs
                    label="Buy Price"
                    min={Math.floor(filterOptions.buyPrice.min)}
                    max={Math.ceil(filterOptions.buyPrice.max)}
                    valueMin={params.minBuyPrice}
                    valueMax={params.maxBuyPrice}
                    onChangeMin={v => handleChange({ minBuyPrice: v })}
                    onChangeMax={v => handleChange({ maxBuyPrice: v })}
                    step={0.01}
                    unit="$"
                />
            )}

            {filterOptions?.effectiveDate && (
                <DateRangePicker
                    label="Effective Date"
                    min={filterOptions.effectiveDate.min}
                    max={filterOptions.effectiveDate.max}
                    valueFrom={params.effectiveFrom}
                    valueTo={params.effectiveTo}
                    onChangeFrom={v => handleChange({ effectiveFrom: v })}
                    onChangeTo={v => handleChange({ effectiveTo: v })}
                />
            )}

            <hr className="border-border" />

            <div className="space-y-1.5">
                <Label className="text-xs font-medium text-muted-foreground">Has Price</Label>
                <Select
                    value={params.hasPrice === true ? 'true' : params.hasPrice === false ? 'false' : 'both'}
                    onValueChange={v => handleChange({ hasPrice: v === 'true' ? true : v === 'false' ? false : undefined })}
                >
                    <SelectTrigger className="h-9">
                        <SelectValue placeholder="Both" />
                    </SelectTrigger>
                    <SelectContent>
                        <SelectItem value="both">Both</SelectItem>
                        <SelectItem value="true">Yes</SelectItem>
                        <SelectItem value="false">No</SelectItem>
                    </SelectContent>
                </Select>
            </div>

            <div className="space-y-1.5">
                <Label className="text-xs font-medium text-muted-foreground">Sort By</Label>
                <Select
                    value={params.sortBy ?? 'haversineMiles'}
                    onValueChange={v => handleChange({ sortBy: v })}
                >
                    <SelectTrigger className="h-9">
                        <SelectValue placeholder="Haversine Miles" />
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
                    value={params.sortDir ?? 'asc'}
                    onValueChange={v => handleChange({ sortDir: v as 'asc' | 'desc' })}
                >
                    <SelectTrigger className="h-9">
                        <SelectValue placeholder="Ascending" />
                    </SelectTrigger>
                    <SelectContent>
                        <SelectItem value="asc">Ascending</SelectItem>
                        <SelectItem value="desc">Descending</SelectItem>
                    </SelectContent>
                </Select>
            </div>

            <hr className="border-border" />

            <div className="space-y-1.5">
                <Label className="text-xs font-medium text-muted-foreground">Radius</Label>
                <div className="flex items-center gap-2">
                    <Input
                        type="number"
                        value={params.radius ?? 500}
                        onChange={e => {
                            const v = parseInt(e.target.value)
                            if (!isNaN(v)) handleChange({ radius: Math.max(1, Math.min(3000, v)) })
                        }}
                        min={1}
                        max={3000}
                        className="w-24"
                    />
                    <span className="text-muted-foreground text-sm">miles</span>
                </div>
            </div>

            <div className="space-y-1.5">
                <Label className="text-xs font-medium text-muted-foreground">Radius Basis</Label>
                <Select
                    value={params.radiusBasis ?? 'haversine'}
                    onValueChange={v => handleChange({ radiusBasis: v as RadiusBasis })}
                >
                    <SelectTrigger className="h-9">
                        <SelectValue />
                    </SelectTrigger>
                    <SelectContent>
                        {RADIUS_BASIS_OPTIONS.map(opt => (
                            <SelectItem key={opt.value} value={opt.value}>{opt.label}</SelectItem>
                        ))}
                    </SelectContent>
                </Select>
            </div>

            <div className="space-y-1.5">
                <Label className="text-xs font-medium text-muted-foreground">Page Size</Label>
                <Select
                    value={String(params.pageSize ?? 50)}
                    onValueChange={v => handleChange({ pageSize: parseInt(v) })}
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

    if (isMobile) {
        return (
            <>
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
                            params.state,
                            params.city,
                            params.consumer,
                            params.material,
                            params.uom,
                            params.po,
                            params.minHaversine !== undefined,
                            params.maxHaversine !== undefined,
                            params.minDistance !== undefined,
                            params.maxDistance !== undefined,
                            params.minBuyPrice !== undefined,
                            params.maxBuyPrice !== undefined,
                            params.effectiveFrom,
                            params.effectiveTo,
                            params.hasPrice !== undefined,
                        ].filter(Boolean).length}</Badge>
                    )}
                </Button>

                <Dialog open={mobileOpen} onOpenChange={setMobileOpen}>
                    <DialogContent className="max-h-[90vh] w-[calc(100%-2rem)] max-w-sm overflow-y-auto sm:max-w-md">
                        <DialogHeader>
                            <DialogTitle>Filters</DialogTitle>
                            <DialogDescription>
                                Filter and sort consumer distances. Changes apply immediately.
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
            </>
        )
    }

    return (
        <div className="flex flex-col gap-4">
            {filterSections}
            {hasActiveFilters && (
                <Button variant="ghost" size="sm" onClick={onReset} className="justify-start">
                    <X className="h-4 w-4 mr-1" />
                    Clear all filters
                </Button>
            )}
        </div>
    )
}