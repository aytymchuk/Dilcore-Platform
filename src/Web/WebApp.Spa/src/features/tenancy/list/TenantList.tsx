import type { ReactNode } from 'react'

import { QueryState } from '@/shared/states/QueryState'

import type { Tenant } from './getTenants'
import { TenantCard } from './TenantCard'
import { useTenants } from './useTenants'

// Every cell has this height, the one with the create card included.
const cellClass = 'h-36 min-w-0'

type Props = {
  header: ReactNode
  createCard: ReactNode
  // What a person without any workspace gets in place of all of the page.
  firstStep: ReactNode
}

function hasNone(tenants: Tenant[]) {
  return tenants.length === 0
}

export function TenantList({ header, createCard, firstStep }: Props) {
  const tenants = useTenants()

  return (
    <QueryState query={tenants} empty={{ when: hasNone, show: firstStep }}>
      {(items) => (
        <>
          {header}
          <ul className="grid grid-cols-1 gap-4 sm:grid-cols-2 md:grid-cols-3 lg:grid-cols-4">
            {items.map((tenant) => (
              <li key={tenant.systemName} className={cellClass}>
                <TenantCard {...tenant} />
              </li>
            ))}
            <li className={cellClass}>{createCard}</li>
          </ul>
        </>
      )}
    </QueryState>
  )
}
