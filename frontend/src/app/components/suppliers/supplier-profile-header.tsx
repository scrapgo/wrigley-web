import { Link } from '@tanstack/react-router'
import { ChevronRight, MapPin, Phone, UserRound } from 'lucide-react'

import { Badge } from '../ui/badge'
import { Card, CardContent } from '../ui/card'
import { htmlToText } from '../../lib/supplier-format'
import type { DataFreshness, SupplierDetail } from '../../lib/supplier-api'
import { FreshnessBadge } from './freshness-badge'
import { SupplierStatusBadges } from './supplier-detail-sections'

type SupplierProfileHeaderSupplier = Pick<
    SupplierDetail,
    'recordId' | 'account' | 'streetAddress' | 'city' | 'state' | 'zipCode'
> &
    Partial<Pick<SupplierDetail, 'mainContactPhone' | 'leadAssignedTo'>>

export function SupplierProfileHeader({
    supplier,
    freshness,
    showInternalDetails = true,
}: {
    supplier: SupplierProfileHeaderSupplier
    freshness: DataFreshness
    showInternalDetails?: boolean
}) {
    const name = htmlToText(supplier.account) || `Supplier #${supplier.recordId}`
    const location = [supplier.city, supplier.state]
        .map((part) => htmlToText(part))
        .filter(Boolean)
        .join(', ')
    const address = [supplier.streetAddress, location, supplier.zipCode]
        .map((part) => htmlToText(part))
        .filter(Boolean)
        .join(' · ')

    return (
        <div className="space-y-3">
            <nav aria-label="Breadcrumb" className="flex items-center gap-1.5 text-sm">
                <Link
                    to="/suppliers"
                    className="font-medium text-muted-foreground transition-colors hover:text-brand-600"
                >
                    Suppliers
                </Link>
                <ChevronRight className="h-3.5 w-3.5 text-muted-foreground" aria-hidden="true" />
                <span className="font-medium text-ink-700" aria-current="page">
                    {name}
                </span>
            </nav>

            <Card>
                <CardContent className="flex flex-col gap-4 p-4 sm:flex-row sm:items-start sm:justify-between sm:p-6">
                    <div className="min-w-0">
                        <div className="flex flex-wrap items-center gap-2">
                            <h2 className="text-xl font-bold text-ink-900">{name}</h2>
                            <Badge variant="neutral">Record #{supplier.recordId}</Badge>
                            <FreshnessBadge freshness={freshness} />
                            {showInternalDetails && <SupplierStatusBadges recordId={supplier.recordId} />}
                        </div>
                        <div className="mt-3 flex flex-col gap-1.5 text-sm text-muted-foreground">
                            {address && (
                                <span className="inline-flex items-center gap-2">
                                    <MapPin className="h-4 w-4 shrink-0" />
                                    {address}
                                </span>
                            )}
                            {showInternalDetails && supplier.mainContactPhone && (
                                <span className="inline-flex items-center gap-2">
                                    <Phone className="h-4 w-4 shrink-0" />
                                    {htmlToText(supplier.mainContactPhone)}
                                </span>
                            )}
                            {showInternalDetails && supplier.leadAssignedTo?.name && (
                                <span className="inline-flex items-center gap-2">
                                    <UserRound className="h-4 w-4 shrink-0" />
                                    Assigned to {supplier.leadAssignedTo.name}
                                </span>
                            )}
                        </div>
                    </div>
                </CardContent>
            </Card>
        </div>
    )
}
