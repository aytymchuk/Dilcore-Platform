import { type ReactNode, useEffect } from 'react'

import { UnavailableState } from './UnavailableState'
import { useCurrentTenant } from './useCurrentTenant'

type Props = {
  tenant: string
  // A refused workspace is answered as a value, so no request behavior hears of it.
  onUnavailable?: () => void
  children: ReactNode
}

// Says once that the workspace is not available, instead of each of its pages saying so.
export function AvailableWorkspace({ tenant, onUnavailable, children }: Props) {
  const { data, isSuccess } = useCurrentTenant(tenant)
  // A failed reload keeps the earlier `null`. The page then shows the error and "Try again".
  const isUnavailable = isSuccess && data === null

  useEffect(() => {
    if (isUnavailable) {
      onUnavailable?.()
    }
  }, [isUnavailable, onUnavailable])

  return isUnavailable ? <UnavailableState /> : children
}
