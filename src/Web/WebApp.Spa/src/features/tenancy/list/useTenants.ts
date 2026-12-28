import { useCallback } from 'react'

import { useRequestQuery } from '@/shared/data/useRequest'
import { useServices } from '@/shared/di/ServicesProvider'

import { getTenants } from './getTenants'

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
