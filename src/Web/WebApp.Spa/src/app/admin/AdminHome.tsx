import { useParams } from 'react-router'

import { useCurrentTenant } from '@/features/tenancy/workspace'

export function AdminHome() {
  // The route has the parameter, so it is always there.
  const { tenant = '' } = useParams()
  // The layout shows no page before the workspace has answered.
  const { data } = useCurrentTenant(tenant)

  return (
    <>
      <h1 className="text-2xl font-semibold break-words">Manage {data?.name ?? tenant}</h1>
      <p className="text-muted-foreground">
        Changes you make here affect everyone in this workspace.
      </p>
    </>
  )
}
