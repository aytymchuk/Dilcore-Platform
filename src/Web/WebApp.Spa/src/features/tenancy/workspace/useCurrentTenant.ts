import { useRequestQuery } from '@/shared/data/useRequest'

import { getCurrentTenant } from './getCurrentTenant'

// The layout asks first. The page and the switcher, which follow at once, read the same answer.
const staleTime = 5000

export function useCurrentTenant(tenant: string) {
  return useRequestQuery(getCurrentTenant, tenant, { staleTime })
}
