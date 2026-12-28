import { Link } from 'react-router'

import type { Tenant } from './getTenants'

// The text is cut, so that every card has the same size. The workspace page shows all of it.
export function TenantCard({ name, systemName, description }: Tenant) {
  return (
    <Link
      to={`/workspaces/${encodeURIComponent(systemName)}`}
      className="flex h-full flex-col gap-2 overflow-hidden rounded-xl border bg-card p-4 outline-none hover:border-primary focus-visible:ring-[3px] focus-visible:ring-ring/50"
    >
      <h2 className="truncate text-lg font-semibold" title={name}>
        {name}
      </h2>
      <p className="line-clamp-3 text-sm break-words text-muted-foreground">{description}</p>
    </Link>
  )
}
