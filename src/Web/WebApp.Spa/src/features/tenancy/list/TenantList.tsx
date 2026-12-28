import type { ReactNode } from 'react'

import { QueryState } from '@/shared/states/QueryState'

import { TenantCard } from './TenantCard'
import { useTenants } from './useTenants'

// Every cell has this height, the one with the create card included.
const cellClass = 'h-36 min-w-0'

export function TenantList({ createCard }: { createCard: ReactNode }) {
  const tenants = useTenants()

  return (
    <QueryState query={tenants}>
      {(items) => (
        <ul className="grid grid-cols-1 gap-4 sm:grid-cols-2 md:grid-cols-3 lg:grid-cols-4">
          {items.map((tenant) => (
            <li key={tenant.systemName} className={cellClass}>
              <TenantCard {...tenant} />
            </li>
          ))}
          <li className={cellClass}>{createCard}</li>
        </ul>
      )}
    </QueryState>
  )
}
