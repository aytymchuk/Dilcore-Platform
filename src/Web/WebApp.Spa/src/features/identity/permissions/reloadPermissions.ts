import type { QueryClient } from '@tanstack/react-query'
import { useCallback } from 'react'

import { useServices } from '@/shared/di/ServicesProvider'

import { getPermissions } from './getPermissions'

// The query key starts with the request's name and the workspace.
export function reloadPermissions(queryClient: QueryClient, tenant: string) {
  void queryClient.invalidateQueries({ queryKey: [getPermissions.name, tenant] })
}

export function useReloadPermissions() {
  const { queryClient, getTenant } = useServices()

  return useCallback(() => {
    const tenant = getTenant()
    if (tenant) {
      reloadPermissions(queryClient, tenant)
    }
  }, [queryClient, getTenant])
}
