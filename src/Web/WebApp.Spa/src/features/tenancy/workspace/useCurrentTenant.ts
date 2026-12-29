import { useCallback } from 'react'

import { useRequestQuery } from '@/shared/data/useRequest'
import { useServices } from '@/shared/di/ServicesProvider'

import { getCurrentTenant } from './getCurrentTenant'

// The layout asks first. The page and the switcher, which follow at once, read the same answer.
const staleTime = 5000

export function useCurrentTenant(tenant: string) {
  return useRequestQuery(getCurrentTenant, tenant, { staleTime })
}

export function useRefreshCurrentTenant() {
  const { queryClient } = useServices()

  return useCallback(
    () => queryClient.invalidateQueries({ queryKey: [getCurrentTenant.name] }),
    [queryClient],
  )
}
