import { createFileRoute, redirect } from '@tanstack/react-router'

import { AppShell } from '../components/app-shell'
import { RequirePermission } from '../components/access'
import { SupplierDashboardPanel } from '../components/suppliers/supplier-dashboard-panel'
import { SupplierProfileHeader } from '../components/suppliers/supplier-profile-header'
import { useSupplierPortal } from '../hooks/useSupplierQueries'

export const Route = createFileRoute('/supplier/dashboard_/$recordId')({
    component: () => (
        <RequirePermission anyOf={['suppliers.view_all', 'suppliers.view_own']}>
            <SupplierDashboardComponent />
        </RequirePermission>
    ),
    beforeLoad: async () => {
        const token = localStorage.getItem('authToken')
        if (!token) {
            throw redirect({ to: '/login' })
        }
    },
    loader: async ({ params }) => {
        const recordId = parseInt(params.recordId)
        if (isNaN(recordId) || recordId < 1) {
            throw redirect({ to: '/suppliers' })
        }
        return { recordId }
    },
})

function SupplierDashboardComponent() {
    const { recordId } = Route.useLoaderData()
    const { data: supplierData } = useSupplierPortal(recordId)

    const supplier = supplierData?.supplier

    return (
        <AppShell
            active="supplier-dashboard"
            title="Supplier Portal"
            subtitle="Loads, payments and requests for this supplier."
        >
            {supplier && supplierData?.freshness && (
                <div className="mb-6">
                    <SupplierProfileHeader
                        supplier={supplier}
                        freshness={supplierData.freshness}
                        showInternalDetails={false}
                    />
                </div>
            )}
            <SupplierDashboardPanel recordId={recordId} />
        </AppShell>
    )
}
