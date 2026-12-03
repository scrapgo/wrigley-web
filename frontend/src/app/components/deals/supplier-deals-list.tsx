import { useState } from 'react'
import { ChevronLeft, ChevronRight, Eye } from 'lucide-react'

import { useSupplierDeals } from '../../hooks/useSupplierQueries'
import { adminErrorMessage } from '../../lib/admin-errors'
import { formatDate } from '../../lib/supplier-format'
import type { SupplierDealListItem } from '../../lib/supplier-api'
import { Badge } from '../ui/badge'
import { Button } from '../ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '../ui/card'
import {
    Table,
    TableBody,
    TableCell,
    TableHead,
    TableHeader,
    TableRow,
} from '../ui/table'
import { DealDetailsDialog } from './deal-details-dialog'

const PAGE_SIZE = 25

export function SupplierDealsList({ recordId }: { recordId: number }) {
    const [skip, setSkip] = useState(0)
    const [selectedDeal, setSelectedDeal] = useState<SupplierDealListItem | null>(null)
    const { data, isLoading, isError, error, refetch } = useSupplierDeals(recordId, {
        skip,
        top: PAGE_SIZE,
    })

    const totalRecords = data?.totalRecords ?? 0
    const totalPages = Math.ceil(totalRecords / PAGE_SIZE)
    const currentPage = Math.floor(skip / PAGE_SIZE) + 1

    return (
        <>
            <Card>
                <CardHeader>
                    <CardTitle className="text-base font-semibold">Opportunities for this supplier</CardTitle>
                </CardHeader>
                <CardContent className="p-0">
                    {isLoading ? (
                        <div className="overflow-x-auto">
                            <Table>
                                <TableHeader>
                                    <TableRow>
                                        <TableHead className="w-20 text-center">Actions</TableHead>
                                        <TableHead>Deal ID</TableHead>
                                        <TableHead>Material</TableHead>
                                        <TableHead>Quantity</TableHead>
                                        <TableHead>Status</TableHead>
                                        <TableHead>Date submitted</TableHead>
                                    </TableRow>
                                </TableHeader>
                                <TableBody>
                                    {Array.from({ length: 4 }, (_, row) => (
                                        <TableRow key={row}>
                                            {Array.from({ length: 6 }, (_, cell) => (
                                                <TableCell key={cell}>
                                                    <div className="h-4 w-24 animate-pulse rounded bg-muted" />
                                                </TableCell>
                                            ))}
                                        </TableRow>
                                    ))}
                                </TableBody>
                            </Table>
                        </div>
                    ) : isError ? (
                        <div className="space-y-3 p-6 text-center text-sm text-muted-foreground">
                            <p>{adminErrorMessage(error)}</p>
                            <Button variant="outline" size="sm" onClick={() => void refetch()}>
                                Try again
                            </Button>
                        </div>
                    ) : !data || data.items.length === 0 ? (
                        <p className="p-6 text-center text-sm text-muted-foreground">
                            No opportunities have been submitted for this supplier yet.
                        </p>
                    ) : (
                        <>
                            <div className="overflow-x-auto">
                                <Table>
                                    <TableHeader>
                                        <TableRow>
                                            <TableHead className="w-20 text-center">Actions</TableHead>
                                            <TableHead>Deal ID</TableHead>
                                            <TableHead>Material</TableHead>
                                            <TableHead>Quantity</TableHead>
                                            <TableHead>Status</TableHead>
                                            <TableHead>Date submitted</TableHead>
                                        </TableRow>
                                    </TableHeader>
                                    <TableBody>
                                        {data.items.map((deal) => (
                                            <TableRow key={deal.recordId}>
                                                <TableCell className="w-20 text-center">
                                                    <Button
                                                        variant="ghost"
                                                        size="sm"
                                                        className="p-1.5"
                                                        aria-label={`View details for deal ${deal.dealId ?? deal.recordId}`}
                                                        title="View deal details"
                                                        onClick={() => setSelectedDeal(deal)}
                                                    >
                                                        <Eye className="h-4 w-4" />
                                                    </Button>
                                                </TableCell>
                                                <TableCell className="font-mono text-xs font-medium">
                                                    {deal.dealId ?? deal.recordId}
                                                </TableCell>
                                                <TableCell>{deal.materialType ?? '—'}</TableCell>
                                                <TableCell>
                                                    {deal.quantity == null
                                                        ? '—'
                                                        : `${deal.quantity.toLocaleString()}${deal.measurement ? ` ${deal.measurement}` : ''}`}
                                                </TableCell>
                                                <TableCell>
                                                    <Badge variant="outline">{deal.status ?? '—'}</Badge>
                                                </TableCell>
                                                <TableCell className="whitespace-nowrap text-muted-foreground">
                                                    {deal.dateCreated ? formatDate(deal.dateCreated.split('T')[0]) : '—'}
                                                </TableCell>
                                            </TableRow>
                                        ))}
                                    </TableBody>
                                </Table>
                            </div>
                            {totalPages > 1 && (
                                <div className="flex items-center justify-center gap-3 p-4">
                                    <Button
                                        variant="outline"
                                        size="sm"
                                        disabled={currentPage <= 1}
                                        aria-label="Previous page"
                                        onClick={() => setSkip(skip - PAGE_SIZE)}
                                    >
                                        <ChevronLeft className="h-4 w-4" />
                                    </Button>
                                    <span className="text-sm text-muted-foreground">
                                        Page {currentPage} of {totalPages}
                                    </span>
                                    <Button
                                        variant="outline"
                                        size="sm"
                                        disabled={currentPage >= totalPages}
                                        aria-label="Next page"
                                        onClick={() => setSkip(skip + PAGE_SIZE)}
                                    >
                                        <ChevronRight className="h-4 w-4" />
                                    </Button>
                                </div>
                            )}
                        </>
                    )}
                </CardContent>
            </Card>
            <DealDetailsDialog
                deal={selectedDeal}
                onOpenChange={(open) => {
                    if (!open) setSelectedDeal(null)
                }}
            />
        </>
    )
}
