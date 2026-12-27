import { Link, useParams } from 'react-router'

import { AppShell } from './AppShell'

export function WorkspaceLayout() {
  const { tenant } = useParams()

  return (
    <AppShell
      title={
        <nav className="flex min-w-0 items-center gap-2">
          <Link to="/" className="font-semibold">
            Dilcore
          </Link>
          <span className="text-muted-foreground">/</span>
          <span className="truncate" title={tenant}>
            {tenant}
          </span>
        </nav>
      }
    />
  )
}
