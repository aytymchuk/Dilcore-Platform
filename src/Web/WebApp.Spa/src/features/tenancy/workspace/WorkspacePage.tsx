import { QueryState } from '@/shared/states/QueryState'

import type { CurrentTenant } from './getCurrentTenant'
import { UnavailableState } from './UnavailableState'
import { useCurrentTenant } from './useCurrentTenant'

// The home of App: which workspace this is, and what it is for.
function TenantHome({ name, description }: CurrentTenant) {
  return (
    <>
      <h1 className="text-2xl font-semibold break-words">{name}</h1>
      {description && (
        <p className="break-words whitespace-pre-line text-muted-foreground">{description}</p>
      )}
    </>
  )
}

export function WorkspacePage({ tenant }: { tenant: string }) {
  const current = useCurrentTenant(tenant)

  return (
    <QueryState query={current}>
      {(found) => (found ? <TenantHome {...found} /> : <UnavailableState />)}
    </QueryState>
  )
}
