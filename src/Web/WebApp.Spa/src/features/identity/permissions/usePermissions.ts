import { useRequestQuery } from '@/shared/data/useRequest'
import { useServices } from '@/shared/di/ServicesProvider'

import { getPermissions } from './getPermissions'

// `data` is missing until the workspace has answered, so treat that as no permissions.
export function usePermissions() {
  const { getTenant } = useServices()

  return useRequestQuery(getPermissions, getTenant() ?? '')
}
