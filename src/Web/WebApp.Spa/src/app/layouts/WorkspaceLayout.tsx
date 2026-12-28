import type { ReactNode } from 'react'
import { Link, Outlet, useParams } from 'react-router'

import { useReloadPermissions } from '@/features/identity/permissions'
import { useKnownTenantName } from '@/features/tenancy/list'
import { AvailableWorkspace, useCurrentTenant } from '@/features/tenancy/workspace'
import { notOpened } from '@/shared/loading/notOpened'
import { renderScreenLoading } from '@/shared/loading/renderScreenLoading'
import { isRefused } from '@/shared/data/RequestError'
import { QueryState } from '@/shared/states/QueryState'
import { WholeScreen } from '@/shared/states/WholeScreen'

import { WorkspaceSwitcher } from '../WorkspaceSwitcher'
import { AppShell } from './AppShell'

function WorkspaceShell({ tenant, children }: { tenant: string; children: ReactNode }) {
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
      {children}
    </AppShell>
  )
}

// The pages are shown once the workspace is known. Until then the loader covers the screen, and
// if the workspace cannot be opened, the message about that takes the loader's place.
function Workspace({ tenant }: { tenant: string }) {
  const reloadPermissions = useReloadPermissions()
  const current = useCurrentTenant(tenant)
  const name = useKnownTenantName(tenant)
  const loading = (cancel?: () => void) => renderScreenLoading(cancel, name)

  if (current.data !== undefined) {
    return (
      <WorkspaceShell tenant={tenant}>
        <AvailableWorkspace tenant={tenant} onUnavailable={reloadPermissions}>
          <Outlet />
        </AvailableWorkspace>
      </WorkspaceShell>
    )
  }

  // A refusal keeps the top bar, which is the way to another workspace.
  const hasFailed = current.isError && isRefused(current.error) === false
  const state = (
    <QueryState
      query={current}
      loading={loading}
      errorTitle={notOpened(name ?? 'This workspace')}
      Frame={hasFailed ? WholeScreen : undefined}
    >
      {() => null}
    </QueryState>
  )

  return hasFailed ? state : <WorkspaceShell tenant={tenant}>{state}</WorkspaceShell>
}

export function WorkspaceLayout() {
  // The route has the parameter, so it is always there.
  const { tenant = '' } = useParams()

  return <Workspace tenant={tenant} />
}
