import { Link, Outlet, useParams } from 'react-router'

import { useReloadPermissions } from '@/features/identity/permissions'
import { AvailableWorkspace } from '@/features/tenancy/workspace'

import { WorkspaceSwitcher } from '../WorkspaceSwitcher'
import { AppShell } from './AppShell'

export function WorkspaceLayout() {
  // The route has the parameter, so it is always there.
  const { tenant = '' } = useParams()
  const reloadPermissions = useReloadPermissions()

  return (
    <AppShell
      title={
        <nav className="flex min-w-0 items-center gap-2">
          <Link to="/" className="font-semibold">
            Dilcore
          </Link>
          <span className="text-muted-foreground">/</span>
          <WorkspaceSwitcher tenant={tenant} />
        </nav>
      }
    >
      <AvailableWorkspace tenant={tenant} onUnavailable={reloadPermissions}>
        <Outlet />
      </AvailableWorkspace>
    </AppShell>
  )
}
