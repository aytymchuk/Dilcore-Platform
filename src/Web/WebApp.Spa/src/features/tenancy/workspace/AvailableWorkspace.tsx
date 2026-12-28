import type { ReactNode } from 'react'

import { UnavailableState } from './UnavailableState'
import { useCurrentTenant } from './useCurrentTenant'

// Says once that the workspace is not available, instead of each of its pages saying so.
export function AvailableWorkspace({ tenant, children }: { tenant: string; children: ReactNode }) {
  const { data } = useCurrentTenant(tenant)
  const isUnavailable = data === null

  return isUnavailable ? <UnavailableState /> : children
}
