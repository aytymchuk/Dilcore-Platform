import { useRequestQuery } from '@/shared/data/useRequest'

import { getCurrentTenant } from './getCurrentTenant'

export function useCurrentTenant(tenant: string) {
  return useRequestQuery(getCurrentTenant, tenant)
}
