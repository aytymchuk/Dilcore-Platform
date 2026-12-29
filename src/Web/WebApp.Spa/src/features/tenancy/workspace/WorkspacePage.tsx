import type { ReactNode } from 'react'

import { QueryState } from '@/shared/states/QueryState'

import type { CurrentTenant } from './getCurrentTenant'
import { UnavailableState } from './UnavailableState'
import { useCurrentTenant } from './useCurrentTenant'

type Props = {
  tenant: string
  // What the page shows once the workspace is known.
  children: (workspace: CurrentTenant) => ReactNode
}

export function WorkspacePage({ tenant, children }: Props) {
  const current = useCurrentTenant(tenant)

  return (
    <QueryState query={current}>
      {(found) => (found ? children(found) : <UnavailableState />)}
    </QueryState>
  )
}
