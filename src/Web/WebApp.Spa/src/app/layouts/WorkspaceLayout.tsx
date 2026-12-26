import { Link, useParams } from 'react-router'

import { AppShell } from './AppShell'

export function WorkspaceLayout() {
  const { tenant } = useParams()

  return (
    <AppShell
      title={
        <nav className="flex items-center gap-2">
          <Link to="/" className="font-semibold">
            Dilcore
          </Link>
          <span className="text-muted-foreground">/</span>
          <span>{tenant}</span>
        </nav>
      }
    />
  )
}
