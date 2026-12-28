import { useCallback } from 'react'

import { useRequestQuery } from '@/shared/data/useRequest'
import { useServices } from '@/shared/di/ServicesProvider'

import { getProfile } from './getProfile'

// Only registering changes the profile, and that refreshes it.
export function useProfile() {
  return useRequestQuery(getProfile, undefined, { sharedByTenants: true, staleTime: Infinity })
}

export function useRefreshProfile() {
  const { queryClient } = useServices()

  return useCallback(
    () => queryClient.invalidateQueries({ queryKey: [getProfile.name] }),
    [queryClient],
  )
}
