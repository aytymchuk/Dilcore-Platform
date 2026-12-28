import { QueryState } from '@/shared/states/QueryState'

import type { CurrentTenant } from './getCurrentTenant'
import { UnavailableState } from './UnavailableState'
import { useCurrentTenant } from './useCurrentTenant'

function TenantDetails({ name, systemName, description }: CurrentTenant) {
  return (
    <>
      <h1 className="text-2xl font-semibold break-words">{name}</h1>
      <dl className="mt-6 grid gap-4 rounded-xl border bg-card p-6">
        <div>
          <dt className="text-sm text-muted-foreground">System name</dt>
          <dd className="break-words">{systemName}</dd>
        </div>
        <div>
          <dt className="text-sm text-muted-foreground">Description</dt>
          <dd className="break-words whitespace-pre-line">{description || 'No description.'}</dd>
        </div>
      </dl>
    </>
  )
}

export function WorkspacePage({ tenant }: { tenant: string }) {
  const current = useCurrentTenant(tenant)

  return (
    <QueryState query={current}>
      {(found) => (found ? <TenantDetails {...found} /> : <UnavailableState />)}
    </QueryState>
  )
}
