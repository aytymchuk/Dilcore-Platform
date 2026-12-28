import { Check } from 'lucide-react'
import { Link } from 'react-router'

import { isRefused } from '@/shared/data/RequestError'
import { accessDeniedTitle } from '@/shared/result/result'
import { DropdownMenuItem, DropdownMenuLabel } from '@/shared/ui/dropdown-menu'

import { useTenants } from './useTenants'

// Mounted only while the menu is open, so the list is asked for only then.
export function SwitcherItems({ current }: { current: string }) {
  const tenants = useTenants()

  // Checked first, so that a list loaded before the refusal is not shown.
  if (isRefused(tenants.error)) {
    return <DropdownMenuLabel role="alert">{accessDeniedTitle}</DropdownMenuLabel>
  }

  if (tenants.data) {
    return tenants.data.map(({ name, systemName }) => (
      <DropdownMenuItem key={systemName} asChild>
        <Link
          to={`/workspaces/${encodeURIComponent(systemName)}`}
          aria-current={systemName === current ? 'page' : undefined}
        >
          <Check className={systemName === current ? undefined : 'invisible'} />
          <span className="truncate" title={name}>
            {name}
          </span>
        </Link>
      </DropdownMenuItem>
    ))
  }

  if (tenants.isError) {
    return (
      // The menu stays open, to show what the new attempt brings.
      <DropdownMenuItem
        onSelect={(event) => {
          event.preventDefault()
          void tenants.refetch()
        }}
      >
        Try again
      </DropdownMenuItem>
    )
  }

  return <DropdownMenuLabel>Loading workspaces…</DropdownMenuLabel>
}
