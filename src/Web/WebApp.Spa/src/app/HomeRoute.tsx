import { CreateTenant } from '@/features/tenancy/create'
import { TenantList, useRefreshTenants } from '@/features/tenancy/list'

// Joins the slices: creating a workspace refreshes the list.
export function HomeRoute() {
  const refreshTenants = useRefreshTenants()

  return (
    <>
      <h1 className="text-2xl font-semibold">Select workspace</h1>
      <p className="mb-6 text-muted-foreground">
        Choose a workspace to continue, or create a new one.
      </p>
      <TenantList createCard={<CreateTenant onSettled={() => void refreshTenants()} />} />
    </>
  )
}
