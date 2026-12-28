import { Link, Outlet, useParams } from 'react-router'

import { useReloadPermissions } from '@/features/identity/permissions'
import { useKnownTenantName } from '@/features/tenancy/list'
import { AvailableWorkspace, useCurrentTenant } from '@/features/tenancy/workspace'
import { renderScreenLoading } from '@/shared/loading/renderScreenLoading'
import { QueryState } from '@/shared/states/QueryState'

import { WorkspaceSwitcher } from '../WorkspaceSwitcher'
import { AppShell } from './AppShell'

// The pages are shown once the workspace is known. Until then the loader covers the screen.
function WorkspaceContent({ tenant }: { tenant: string }) {
  const reloadPermissions = useReloadPermissions()
  const current = useCurrentTenant(tenant)
  const name = useKnownTenantName(tenant)

  if (current.data === undefined) {
    return (
      <QueryState query={current} loading={(cancel) => renderScreenLoading(cancel, name)}>
        {() => null}
      </QueryState>
    )
  }

  return (
    <AvailableWorkspace tenant={tenant} onUnavailable={reloadPermissions}>
      <Outlet />
    </AvailableWorkspace>
  )
}

export function WorkspaceLayout() {
  // The route has the parameter, so it is always there.
  const { tenant = '' } = useParams()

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
      <WorkspaceContent tenant={tenant} />
    </AppShell>
  )
}
