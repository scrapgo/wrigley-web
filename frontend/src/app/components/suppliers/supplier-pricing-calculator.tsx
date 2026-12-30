import { useEffect, useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { AlertCircle, Calculator, CheckCircle2, List, Save } from 'lucide-react'

import { Button } from '../ui/button'
import {
    Dialog,
    DialogContent,
    DialogDescription,
    DialogFooter,
    DialogHeader,
    DialogTitle,
    DialogTrigger,
} from '../ui/dialog'
import { InfoTip } from '../ui/info-tip'
import { Input } from '../ui/input'
import { Label } from '../ui/label'
import { Badge } from '../ui/badge'
import { Tabs, TabsContent, TabsList, TabsTrigger } from '../ui/tabs'
import { adminErrorMessage } from '../../lib/admin-errors'
import { formatCurrency, formatNumber } from '../../lib/supplier-format'
import {
    useSupplierTargetPricing,
    useUpdateSupplierTargetPricingProgressRail,
} from '../../hooks/useSupplierQueries'
import type { SupplierTargetPricingProgressRailInput } from '../../lib/supplier-api'

interface SupplierPricingCalculatorProps {
    recordId: number
    supplierName: string
}

type View = 'calculator' | 'breakdown'
type Source = 'user' | 'lookup' | 'formula'

interface PricingForm {
    targetFreightCost: string
    targetFreightPerUom: string
    targetOffer: string
}

function numericValue(value: string | undefined): number | null {
    if (value == null || value.trim() === '') return null
    const parsed = Number(value)
    return Number.isFinite(parsed) ? parsed : null
}

function currencyWithUom(value: number | null, uom: string): string {
    return value == null ? '—' : `${formatCurrency(value)} / ${uom}`
}

function SourceBadge({ source }: { source: Source }) {
    const config: Record<Source, { label: string; className: string }> = {
        user: { label: 'User entered', className: 'border-blue-200 bg-blue-50 text-blue-800' },
        lookup: { label: 'System lookup', className: 'border-border bg-muted text-muted-foreground' },
        formula: { label: 'System formula', className: 'border-brand-200 bg-brand-100 text-brand-800' },
    }

    return (
        <Badge className={`px-2 py-0.5 text-[0.65rem] font-medium ${config[source].className}`}>
            {config[source].label}
        </Badge>
    )
}

function ReadOnlyRow({
    label,
    value,
    source,
    tooltip,
}: {
    label: string
    value: string
    source: Source
    tooltip: 'targetConsumerAccount' | 'targetConsumerPrice'
}) {
    return (
        <div className="flex items-center justify-between gap-3 border-b border-border px-3 py-2.5 last:border-0">
            <div className="min-w-0">
                <span className="inline-flex items-center text-xs font-medium text-ink-800">
                    {label}
                </span>
                <InfoTip field={tooltip} align="start" className="ml-1" />
                <p className="truncate text-sm font-medium text-ink-900">{value}</p>
            </div>
            <SourceBadge source={source} />
        </div>
    )
}

function FormulaCard({
    title,
    source,
    formula,
    calculation,
}: {
    title: string
    source: Source
    formula: string
    calculation: string
}) {
    return (
        <section className="rounded-lg border border-brand-200 bg-brand-50 p-3">
            <div className="mb-1 flex items-center justify-between gap-2">
                <h3 className="text-xs font-semibold text-brand-900">{title}</h3>
                <SourceBadge source={source} />
            </div>
            <p className="text-xs leading-relaxed text-ink-700">
                <span className="font-medium text-ink-900">Formula:</span> {formula}
            </p>
            <p className="mt-1.5 break-words font-mono text-xs text-brand-800">{calculation}</p>
        </section>
    )
}

export function SupplierPricingCalculator({
    recordId,
    supplierName,
}: SupplierPricingCalculatorProps) {
    const [open, setOpen] = useState(false)
    const [view, setView] = useState<View>('calculator')
    const [saveError, setSaveError] = useState<string | null>(null)
    const [saveNotice, setSaveNotice] = useState<string | null>(null)

    const {
        data,
        isLoading,
        isError,
        error,
    } = useSupplierTargetPricing(recordId)
    const pricing = data?.targetPricingProgressRail
    const uom = pricing?.targetUom ?? 'NT'
    const updateMutation = useUpdateSupplierTargetPricingProgressRail()

    const {
        register,
        reset,
        handleSubmit,
        control,
        formState: { errors },
    } = useForm<PricingForm>({
        defaultValues: {
            targetFreightCost: '',
            targetFreightPerUom: '',
            targetOffer: '',
        },
    })

    const values = useWatch({ control })
    const freightCost = numericValue(values.targetFreightCost)
    const freightPerUom = numericValue(values.targetFreightPerUom)
    const targetOffer = numericValue(values.targetOffer)
    const freightCostPerUom =
        freightCost != null && freightPerUom != null && freightPerUom > 0
            ? freightCost / freightPerUom
            : null
    const breakEven =
        pricing?.targetConsumerPrice != null && freightCostPerUom != null
            ? pricing.targetConsumerPrice - freightCostPerUom
            : null
    const offerMargin =
        breakEven != null && targetOffer != null ? breakEven - targetOffer : null

    useEffect(() => {
        if (!pricing) return
        reset({
            targetFreightCost: pricing.targetFreightCost?.toString() ?? '',
            targetFreightPerUom: pricing.targetFreightPerUom?.toString() ?? '',
            targetOffer: pricing.targetOffer?.toString() ?? '',
        })
    }, [pricing, reset])

    const openDialog = (nextOpen: boolean) => {
        setOpen(nextOpen)
        if (nextOpen) {
            setView('calculator')
            setSaveError(null)
            setSaveNotice(null)
            updateMutation.reset()
            if (pricing) {
                reset({
                    targetFreightCost: pricing.targetFreightCost?.toString() ?? '',
                    targetFreightPerUom: pricing.targetFreightPerUom?.toString() ?? '',
                    targetOffer: pricing.targetOffer?.toString() ?? '',
                })
            }
        }
    }

    const onSubmit = async (formValues: PricingForm) => {
        if (!pricing) {
            setSaveError('Pricing data is unavailable. Refresh the supplier and try again.')
            return
        }

        setSaveError(null)
        setSaveNotice(null)
        const request: SupplierTargetPricingProgressRailInput = {
            targetOffer: Number(formValues.targetOffer),
            targetUom: pricing.targetUom,
            trucksPerWeek: pricing.trucksPerWeek,
            targetFreightPerUom: Number(formValues.targetFreightPerUom),
            targetFreightCost: Number(formValues.targetFreightCost),
        }

        try {
            const saved = await updateMutation.mutateAsync({ recordId, request })
            if (!saved.targetPricingProgressRail) {
                setSaveNotice(
                    'Your inputs were saved, but refreshed formula values were unavailable. Close and reopen the calculator to refresh.'
                )
                return
            }
            openDialog(false)
        } catch (saveFailure) {
            setSaveError(adminErrorMessage(saveFailure))
        }
    }

    const isSaving = updateMutation.isPending
    const priceUnavailable = pricing?.targetConsumerPrice == null
    const triggerDisabled = isLoading || isError || !pricing

    return (
        <>
            <Dialog open={open} onOpenChange={openDialog}>
                <DialogTrigger asChild>
                    <Button variant="outline" size="sm" disabled={triggerDisabled}>
                        <Calculator className="h-4 w-4" />
                        Calculate Pricing
                    </Button>
                </DialogTrigger>
                <DialogContent className="flex max-h-[90dvh] w-[calc(100%-2rem)] max-w-xl flex-col gap-0 overflow-hidden p-0">
                    <DialogHeader className="border-b border-border p-5 pb-4">
                        <DialogTitle className="text-base font-semibold">
                            Calculate Supplier Pricing
                        </DialogTitle>
                        <DialogDescription className="text-xs">
                            {supplierName}
                            {pricing?.targetMaterial ? ` · ${pricing.targetMaterial}` : ''}
                            {pricing?.targetConsumerAccount
                                ? ` · ${pricing.targetConsumerAccount}`
                                : ''}
                        </DialogDescription>
                    </DialogHeader>

                    <form onSubmit={handleSubmit(onSubmit)} className="flex min-h-0 flex-1 flex-col">
                        <Tabs
                            value={view}
                            onValueChange={(next) => setView(next as View)}
                            className="flex min-h-0 flex-1 flex-col"
                        >
                            <TabsList className="grid h-12 w-full shrink-0 grid-cols-2 rounded-none border-0 border-b px-5 shadow-none">
                                <TabsTrigger value="calculator" className="text-sm">
                                    <Calculator className="h-4 w-4" />
                                    Calculator
                                </TabsTrigger>
                                <TabsTrigger value="breakdown" className="text-sm">
                                    <List className="h-4 w-4" />
                                    Formula Breakdown
                                </TabsTrigger>
                            </TabsList>

                            <TabsContent
                                value="calculator"
                                className="mt-0 min-h-0 flex-1 space-y-4 overflow-y-auto p-4 sm:p-5"
                            >
                                <div className="overflow-hidden rounded-lg border border-border">
                                    <ReadOnlyRow
                                        label="Target Consumer"
                                        value={pricing?.targetConsumerAccount ?? 'No linked consumer'}
                                        source="lookup"
                                        tooltip="targetConsumerAccount"
                                    />
                                    <ReadOnlyRow
                                        label="Target Consumer Price"
                                        value={currencyWithUom(pricing?.targetConsumerPrice ?? null, uom)}
                                        source="lookup"
                                        tooltip="targetConsumerPrice"
                                    />
                                </div>

                                {priceUnavailable && (
                                    <div className="flex gap-2 rounded-lg border border-amber-200 bg-amber-50 p-3 text-xs text-amber-900">
                                        <AlertCircle className="mt-0.5 h-4 w-4 shrink-0" />
                                        <p>
                                            No linked consumer price is available. You can save the pricing inputs,
                                            but break-even and margin cannot be calculated until a target price is linked.
                                        </p>
                                    </div>
                                )}

                                <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
                                    <div className="space-y-1.5">
                                        <div className="flex items-center gap-1">
                                            <Label htmlFor="target-freight-cost">
                                            Target Freight Cost
                                            </Label>
                                            <InfoTip field="targetFreightCost" align="start" />
                                        </div>
                                        <div className="relative">
                                            <span className="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 text-sm text-muted-foreground">
                                                $
                                            </span>
                                            <Input
                                                id="target-freight-cost"
                                                type="number"
                                                inputMode="decimal"
                                                min="0"
                                                step="0.01"
                                                aria-invalid={Boolean(errors.targetFreightCost)}
                                                aria-describedby={
                                                    errors.targetFreightCost
                                                        ? 'target-freight-cost-error'
                                                        : 'target-freight-cost-help'
                                                }
                                                className="pl-7"
                                                disabled={isSaving}
                                                {...register('targetFreightCost', {
                                                    required: 'Enter a freight cost.',
                                                    validate: (value) =>
                                                        (Number.isFinite(Number(value)) &&
                                                            Number(value) >= 0) ||
                                                        'Enter an amount of 0 or more.',
                                                })}
                                            />
                                        </div>
                                        <p
                                            id={
                                                errors.targetFreightCost
                                                    ? 'target-freight-cost-error'
                                                    : 'target-freight-cost-help'
                                            }
                                            className={
                                                errors.targetFreightCost
                                                    ? 'text-xs text-red-700'
                                                    : 'text-xs text-muted-foreground'
                                            }
                                        >
                                            {errors.targetFreightCost?.message ?? 'Flat rate per load.'}
                                        </p>
                                    </div>

                                    <div className="space-y-1.5">
                                        <div className="flex items-center gap-1">
                                            <Label htmlFor="target-freight-per-uom">
                                                Tons per Load (FR/UOM)
                                            </Label>
                                            <InfoTip field="targetFreightPerUom" align="start" />
                                        </div>
                                        <div className="flex">
                                            <Input
                                                id="target-freight-per-uom"
                                                type="number"
                                                inputMode="decimal"
                                                min="0.01"
                                                step="0.01"
                                                aria-invalid={Boolean(errors.targetFreightPerUom)}
                                                aria-describedby={
                                                    errors.targetFreightPerUom
                                                        ? 'target-freight-per-uom-error'
                                                        : 'target-freight-per-uom-help'
                                                }
                                                className="rounded-r-none"
                                                disabled={isSaving}
                                                {...register('targetFreightPerUom', {
                                                    required: 'Enter tons per load.',
                                                    validate: (value) =>
                                                        (Number.isFinite(Number(value)) &&
                                                            Number(value) > 0) ||
                                                        'Enter a value greater than 0.',
                                                })}
                                            />
                                            <span className="inline-flex min-w-12 items-center justify-center rounded-r-md border border-l-0 border-input bg-muted px-3 text-sm text-muted-foreground">
                                                {uom}
                                            </span>
                                        </div>
                                        <p
                                            id={
                                                errors.targetFreightPerUom
                                                    ? 'target-freight-per-uom-error'
                                                    : 'target-freight-per-uom-help'
                                            }
                                            className={
                                                errors.targetFreightPerUom
                                                    ? 'text-xs text-red-700'
                                                    : 'text-xs text-muted-foreground'
                                            }
                                        >
                                            {errors.targetFreightPerUom?.message ??
                                                'Load quantity used to calculate freight cost per UOM.'}
                                        </p>
                                    </div>

                                    <div className="space-y-1.5 sm:col-span-2">
                                        <div className="flex items-center gap-1">
                                            <Label htmlFor="target-offer">Target Offer (to Supplier)</Label>
                                            <InfoTip field="targetOffer" align="start" />
                                        </div>
                                        <div className="flex">
                                            <div className="relative min-w-0 flex-1">
                                                <span className="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 text-sm text-muted-foreground">
                                                    $
                                                </span>
                                                <Input
                                                    id="target-offer"
                                                    type="number"
                                                    inputMode="decimal"
                                                    min="0"
                                                    step="0.01"
                                                    aria-invalid={Boolean(errors.targetOffer)}
                                                    aria-describedby={
                                                        errors.targetOffer
                                                            ? 'target-offer-error'
                                                            : 'target-offer-help'
                                                    }
                                                    className="rounded-r-none pl-7"
                                                    disabled={isSaving}
                                                    {...register('targetOffer', {
                                                        required: 'Enter a target offer.',
                                                        validate: (value) =>
                                                            (Number.isFinite(Number(value)) &&
                                                                Number(value) >= 0) ||
                                                            'Enter an amount of 0 or more.',
                                                    })}
                                                />
                                            </div>
                                            <span className="inline-flex items-center rounded-r-md border border-l-0 border-input bg-muted px-3 text-sm text-muted-foreground">
                                                / {uom}
                                            </span>
                                        </div>
                                        <p
                                            id={
                                                errors.targetOffer
                                                    ? 'target-offer-error'
                                                    : 'target-offer-help'
                                            }
                                            className={
                                                errors.targetOffer
                                                    ? 'text-xs text-red-700'
                                                    : 'text-xs text-muted-foreground'
                                            }
                                        >
                                            {errors.targetOffer?.message ?? `Offer amount per ${uom}.`}
                                        </p>
                                    </div>
                                </div>

                                <div className="rounded-lg border border-brand-200 bg-brand-50 p-3">
                                    <div className="space-y-3">
                                        <div className="flex items-start justify-between gap-3">
                                            <div>
                                                <h3 className="text-sm font-semibold text-ink-900">
                                                    Target Break-Even Price
                                                </h3>
                                                <p className="mt-1 text-xs text-muted-foreground">
                                                    {pricing?.targetConsumerPrice != null &&
                                                    freightCostPerUom != null
                                                        ? `${formatCurrency(pricing.targetConsumerPrice)} Consumer Price − ${formatCurrency(freightCostPerUom)} Freight Cost`
                                                        : 'Requires a consumer price and valid freight inputs.'}
                                                </p>
                                            </div>
                                            <span className="shrink-0 text-right text-sm font-semibold tabular-nums text-ink-900">
                                                {currencyWithUom(breakEven, uom)}
                                            </span>
                                        </div>
                                        <div className="border-t border-brand-200" />
                                        <div className="flex items-start justify-between gap-3">
                                            <div>
                                                <h3 className="text-sm font-semibold text-ink-900">
                                                    Target Offer Margin
                                                </h3>
                                                <p className="mt-1 text-xs text-muted-foreground">
                                                    {breakEven != null && targetOffer != null
                                                        ? `${formatCurrency(breakEven)} Break-Even − ${formatCurrency(targetOffer)} Offer`
                                                        : 'Requires a break-even price and target offer.'}
                                                </p>
                                            </div>
                                            <span className="shrink-0 text-right text-base font-bold tabular-nums text-brand-700">
                                                {currencyWithUom(offerMargin, uom)}
                                            </span>
                                        </div>
                                    </div>
                                </div>
                                <p className="text-xs text-muted-foreground">
                                    Calculations preview your inputs. Quickbase recalculates formula fields when you save.
                                </p>
                            </TabsContent>

                            <TabsContent
                                value="breakdown"
                                className="mt-0 min-h-0 flex-1 space-y-3 overflow-y-auto p-4 sm:p-5"
                            >
                                <div className="flex flex-wrap gap-2">
                                    <SourceBadge source="user" />
                                    <SourceBadge source="lookup" />
                                    <SourceBadge source="formula" />
                                </div>
                                <div className="overflow-hidden rounded-lg border border-border">
                                    <ReadOnlyRow
                                        label="Target Consumer Price"
                                        value={currencyWithUom(pricing?.targetConsumerPrice ?? null, uom)}
                                        source="lookup"
                                        tooltip="targetConsumerPrice"
                                    />
                                    <div className="flex items-center justify-between gap-3 border-b border-border px-3 py-2.5">
                                        <span className="text-xs font-medium text-ink-800">Target Freight Cost</span>
                                        <span className="text-sm font-medium tabular-nums text-ink-900">
                                            {freightCost == null ? '—' : formatCurrency(freightCost)}
                                        </span>
                                    </div>
                                    <div className="flex items-center justify-between gap-3 border-b border-border px-3 py-2.5">
                                        <span className="text-xs font-medium text-ink-800">
                                            Tons per Load (FR/UOM)
                                        </span>
                                        <span className="text-sm font-medium tabular-nums text-ink-900">
                                            {freightPerUom == null
                                                ? '—'
                                                : `${formatNumber(freightPerUom)} ${uom}`}
                                        </span>
                                    </div>
                                    <div className="flex items-center justify-between gap-3 px-3 py-2.5">
                                        <span className="text-xs font-medium text-ink-800">Target Offer</span>
                                        <span className="text-sm font-medium tabular-nums text-ink-900">
                                            {currencyWithUom(targetOffer, uom)}
                                        </span>
                                    </div>
                                </div>

                                <FormulaCard
                                    title="Target Cost of Freight"
                                    source="formula"
                                    formula="Target Freight Cost ÷ Tons per Load (FR/UOM)"
                                    calculation={
                                        freightCost != null &&
                                        freightPerUom != null &&
                                        freightPerUom > 0 &&
                                        freightCostPerUom != null
                                            ? `${formatCurrency(freightCost)} ÷ ${formatNumber(freightPerUom)} ${uom} = ${currencyWithUom(freightCostPerUom, uom)}`
                                            : 'Enter a freight cost and a load quantity greater than 0.'
                                    }
                                />
                                <FormulaCard
                                    title="Target Break-Even"
                                    source="formula"
                                    formula="Target Consumer Price − Target Cost of Freight"
                                    calculation={
                                        pricing?.targetConsumerPrice != null &&
                                        freightCostPerUom != null &&
                                        breakEven != null
                                            ? `${formatCurrency(pricing.targetConsumerPrice)} − ${formatCurrency(freightCostPerUom)} = ${currencyWithUom(breakEven, uom)}`
                                            : 'A linked consumer price and valid freight inputs are required.'
                                    }
                                />
                                <FormulaCard
                                    title="Target Offer Margin"
                                    source="formula"
                                    formula="Target Break-Even − Target Offer"
                                    calculation={
                                        breakEven != null && targetOffer != null && offerMargin != null
                                            ? `${formatCurrency(breakEven)} − ${formatCurrency(targetOffer)} = ${currencyWithUom(offerMargin, uom)}`
                                            : 'A break-even price and target offer are required.'
                                    }
                                />
                            </TabsContent>
                        </Tabs>

                        {(saveError || saveNotice) && (
                            <div
                                role={saveError ? 'alert' : 'status'}
                                className={
                                    saveError
                                        ? 'mx-4 mb-3 flex gap-2 rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-800 sm:mx-5'
                                        : 'mx-4 mb-3 flex gap-2 rounded-lg border border-amber-200 bg-amber-50 p-3 text-sm text-amber-900 sm:mx-5'
                                }
                            >
                                {saveError ? (
                                    <AlertCircle className="mt-0.5 h-4 w-4 shrink-0" />
                                ) : (
                                    <CheckCircle2 className="mt-0.5 h-4 w-4 shrink-0" />
                                )}
                                <p>{saveError ?? saveNotice}</p>
                            </div>
                        )}

                        <DialogFooter className="border-t border-border p-4 sm:flex-row sm:items-center sm:justify-between sm:p-5">
                            <p className="hidden text-xs text-muted-foreground sm:block">
                                Saves inputs to the Suppliers table
                            </p>
                            <div className="flex flex-col-reverse gap-2 sm:flex-row">
                                <Button
                                    type="button"
                                    variant="outline"
                                    size="sm"
                                    onClick={() => openDialog(false)}
                                    disabled={isSaving}
                                >
                                    Cancel
                                </Button>
                                <Button type="submit" size="sm" disabled={isSaving || !pricing}>
                                    {isSaving ? (
                                        <>
                                            <Save className="h-4 w-4 animate-pulse" />
                                            Saving…
                                        </>
                                    ) : (
                                        <>
                                            <Save className="h-4 w-4" />
                                            Save to Suppliers Table
                                        </>
                                    )}
                                </Button>
                            </div>
                        </DialogFooter>
                    </form>
                </DialogContent>
            </Dialog>

            {isError && (
                <p className="mt-1 text-xs text-red-700" role="alert">
                    Could not load pricing: {adminErrorMessage(error)}
                </p>
            )}
        </>
    )
}
