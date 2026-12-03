import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from '../ui/dialog'
import type { DealListItem } from '../../lib/supplier-api'
import { formatCurrency, formatDate } from '../../lib/supplier-format'

export type DealDetails = Pick<
    DealListItem,
    'recordId' | 'dealId' | 'materialType' | 'quantity' |
    'measurement' | 'preparation' | 'availability' | 'targetPrice' | 'status' | 'dateCreated'
> & { supplierAccount?: string | null }

export function DealDetailsDialog({
    deal,
    onOpenChange,
}: {
    deal: DealDetails | null
    onOpenChange: (open: boolean) => void
}) {
    const quantity = deal?.quantity == null
        ? null
        : `${deal.quantity.toLocaleString()}${deal.measurement ? ` ${deal.measurement}` : ''}`

    const details = deal ? [
        ['Supplier', deal.supplierAccount],
        ['Material', deal.materialType],
        ['Quantity', quantity],
        ['Preparation', deal.preparation],
        ['Availability', deal.availability],
        ['Asking price', deal.targetPrice == null ? null : formatCurrency(deal.targetPrice)],
        ['Status', deal.status],
        ['Date submitted', deal.dateCreated ? formatDate(deal.dateCreated.split('T')[0]) : null],
    ] as const : []

    return (
        <Dialog open={deal !== null} onOpenChange={onOpenChange}>
            <DialogContent className="max-h-[90vh] overflow-y-auto sm:max-w-xl">
                <DialogHeader>
                    <DialogTitle>Deal Opportunity</DialogTitle>
                    <DialogDescription>
                        Deal ID: {deal?.dealId ?? deal?.recordId ?? '—'}
                    </DialogDescription>
                </DialogHeader>
                <dl className="grid grid-cols-1 gap-4 py-2 sm:grid-cols-2">
                    {details.map(([label, value]) => (
                        <div key={label} className="min-w-0 space-y-1">
                            <dt className="text-xs font-medium text-muted-foreground">{label}</dt>
                            <dd className="break-words text-sm font-medium text-ink-900">{value ?? '—'}</dd>
                        </div>
                    ))}
                </dl>
            </DialogContent>
        </Dialog>
    )
}
