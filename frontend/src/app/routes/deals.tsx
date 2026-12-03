import { createFileRoute, useSearch, useNavigate } from '@tanstack/react-router'
import { z } from 'zod'
import { useMemo } from 'react'
import { RefreshCw, Download } from 'lucide-react'

import { AppShell } from '../components/app-shell'
import { RequirePermission } from '../components/access'
import { Button } from '../components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '../components/ui/card'
import { Badge } from '../components/ui/badge'
import { DealPipelineTable } from '../components/deals/deal-pipeline-table'
import { DealPipelineFilters } from '../components/deals/deal-pipeline-filters'
import { useDeals } from '../hooks/useSupplierQueries'
import type { DealListParams } from '../lib/supplier-api'

const SearchSchema = z.object({
    status: z.array(z.string()).optional(),
    supplierId: z.coerce.number().optional(),
    dateFrom: z.string().optional(),
    dateTo: z.string().optional(),
    skip: z.coerce.number().optional(),
    top: z.coerce.number().optional(),
    sortBy: z.string().optional(),
    sortDir: z.enum(['asc', 'desc']).optional(),
    search: z.string().optional(),
})

export const Route = createFileRoute('/deals')({
    validateSearch: SearchSchema,
    component: () => (
        <RequirePermission anyOf={['suppliers.view_all']}>
            <DealPipelinePage />
        </RequirePermission>
    ),
})

const DEFAULT_PARAMS: DealListParams = {
    skip: 0,
    top: 50,
    sortBy: 'DateCreated',
    sortDir: 'desc',
}

function DealPipelinePage() {
    const search = useSearch({ from: '/deals' })
    const navigate = useNavigate({ from: '/deals' })

    // Derive params directly from search params (no local state sync needed)
    const params: DealListParams = useMemo(() => ({
        ...DEFAULT_PARAMS,
        ...(search.status?.length && { status: search.status }),
        ...(search.supplierId && { supplierId: search.supplierId }),
        ...(search.dateFrom && { dateFrom: search.dateFrom }),
        ...(search.dateTo && { dateTo: search.dateTo }),
        ...(search.skip && { skip: search.skip }),
        ...(search.top && { top: search.top }),
        ...(search.sortBy && { sortBy: search.sortBy }),
        ...(search.sortDir && { sortDir: search.sortDir }),
        ...(search.search && { search: search.search }),
    }), [search])

    const { data, isLoading, refetch } = useDeals(params)

    const handleParamsChange = (newParams: DealListParams) => {
        const newSearch: Record<string, unknown> = {}
        for (const [key, value] of Object.entries(newParams)) {
            if (value !== undefined && value !== null && value !== '' && !(Array.isArray(value) && value.length === 0)) {
                newSearch[key] = value
            }
        }
        navigate({ search: newSearch })
    }

    const handleReset = () => {
        navigate({ search: {} })
    }

    const hasActiveFilters = params.status?.length || params.supplierId || params.dateFrom || params.dateTo || params.search
    const totalRecords = data?.totalRecords ?? 0

    return (
        <AppShell
            active="deals"
            title="Deal Pipeline"
            subtitle="All deal opportunities across suppliers. Filter, sort, and track deal progress."
            actions={
                <Button size="sm" onClick={() => void refetch()}>
                    <RefreshCw className="h-4 w-4" />
                    Refresh
                </Button>
            }
        >
            {/* Filters */}
            <Card className="mb-6">
                <CardHeader className="flex flex-row items-center justify-between space-y-0">
                    <CardTitle className="text-base font-semibold">Filters</CardTitle>
                    {hasActiveFilters && (
                        <Button variant="ghost" size="sm" onClick={handleReset}>
                            Clear filters
                        </Button>
                    )}
                </CardHeader>
                <CardContent className="pt-0">
                    <DealPipelineFilters
                        params={params}
                        onChange={handleParamsChange}
                        onReset={handleReset}
                    />
                </CardContent>
            </Card>

            {/* Results Summary */}
            <div className="mb-4 flex flex-col gap-2 sm:flex-row sm:items-center sm:justify-between">
                <div className="flex flex-wrap items-center gap-2 text-sm text-muted-foreground">
                    <span>{totalRecords} {totalRecords === 1 ? 'deal' : 'deals'} found</span>
                    {data?.freshness && (
                        <Badge variant="outline" className="gap-1">
                            <span className="h-1.5 w-1.5 rounded-full bg-brand-500" />
                            {data.freshness.source}
                        </Badge>
                    )}
                </div>
                <div className="flex items-center gap-2">
                    <Button variant="outline" size="sm" disabled>
                        <Download className="h-4 w-4" />
                        Export
                    </Button>
                </div>
            </div>

            {/* Deals Table */}
            <Card>
                <CardContent className="p-0">
                    <DealPipelineTable
                        data={data}
                        isLoading={isLoading}
                        params={params}
                        onParamsChange={handleParamsChange}
                    />
                </CardContent>
            </Card>
        </AppShell>
    )
}