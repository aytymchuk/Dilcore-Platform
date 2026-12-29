import { useNavigate } from 'react-router'

import { CreateFirstTenant, CreateTenant } from '@/features/tenancy/create'
import { TenantList, useRefreshTenants } from '@/features/tenancy/list'

function HomeHeader() {
  return (
    <>
      <h1 className="text-2xl font-semibold">Select workspace</h1>
      <p className="mb-6 text-muted-foreground">
        Choose a workspace to continue, or create a new one.
      </p>
    </>
  )
}

// Joins the slices: creating a workspace refreshes the list, and the first one is opened.
export function HomeRoute() {
  const navigate = useNavigate()
  const refreshTenants = useRefreshTenants()
  const refresh = () => void refreshTenants()
  const open = (systemName: string) =>
    void navigate(`/workspaces/${encodeURIComponent(systemName)}`)

  return (
    <TenantList
      header={<HomeHeader />}
      createCard={<CreateTenant onSettled={refresh} />}
      firstStep={<CreateFirstTenant onCreated={open} onSettled={refresh} />}
    />
  )
}
