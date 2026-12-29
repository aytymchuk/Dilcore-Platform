import { useCallback } from 'react'

import { useRequestQuery } from '@/shared/data/useRequest'
import { useServices } from '@/shared/di/ServicesProvider'

import { getTenants, type Tenant } from './getTenants'

// The list is the person's own, so it is the same in every workspace.
export function useTenants() {
  return useRequestQuery(getTenants, undefined, { sharedByTenants: true })
}

export function useRefreshTenants() {
  const { queryClient } = useServices()

  return useCallback(
    () => queryClient.invalidateQueries({ queryKey: [getTenants.name] }),
    [queryClient],
  )
}

// The name from a list that has been loaded already, without asking for one.
export function useKnownTenantName(systemName: string) {
  const { queryClient } = useServices()
  const lists = queryClient.getQueriesData<Tenant[]>({ queryKey: [getTenants.name] })
  const tenants = lists.flatMap(([, list]) => list ?? [])

  return tenants.find((tenant) => tenant.systemName === systemName)?.name
}
