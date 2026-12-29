import type { ReactNode } from 'react'
import { Outlet, useParams } from 'react-router'

import { useReloadPermissions } from '@/features/identity/permissions'
import { useKnownTenantName } from '@/features/tenancy/list'
import { AvailableWorkspace, useCurrentTenant } from '@/features/tenancy/workspace'
import { notOpened } from '@/shared/loading/notOpened'
import { renderScreenLoading } from '@/shared/loading/renderScreenLoading'
import { isRefused } from '@/shared/data/RequestError'
import { QueryState } from '@/shared/states/QueryState'
import { WholeScreen } from '@/shared/states/WholeScreen'

import { AdminMark } from '../AdminMark'
import { AreaFrame } from '../AreaFrame'
import { AreaSwitch } from '../AreaSwitch'
import { WorkspaceTitle } from '../WorkspaceTitle'
import { AppShell } from './AppShell'

type ShellProps = { tenant: string; mark?: ReactNode; actions?: ReactNode; children: ReactNode }

function WorkspaceShell({ tenant, mark, actions, children }: ShellProps) {
  const title = <WorkspaceTitle tenant={tenant} mark={mark} />

  return (
    <AppShell className="h-svh" title={title} actions={actions}>
      {children}
    </AppShell>
  )
}

// A workspace that cannot be opened has no areas, so neither a menu nor a switch.
function WithoutAreas({ tenant, children }: ShellProps) {
  return (
    <WorkspaceShell tenant={tenant}>
      <main className="min-h-0 flex-1 overflow-y-auto px-4 py-8">{children}</main>
    </WorkspaceShell>
  )
}

function Areas({ tenant }: { tenant: string }) {
  return (
    <WorkspaceShell tenant={tenant} mark={<AdminMark />} actions={<AreaSwitch tenant={tenant} />}>
      <AreaFrame tenant={tenant}>
        <Outlet />
      </AreaFrame>
    </WorkspaceShell>
  )
}

// The pages are shown once the workspace is known. Until then the loader covers the screen, and
// if the workspace cannot be opened, the message about that takes the loader's place.
function Workspace({ tenant }: { tenant: string }) {
  const reloadPermissions = useReloadPermissions()
  const current = useCurrentTenant(tenant)
  const name = useKnownTenantName(tenant)
  const loading = (cancel?: () => void) => renderScreenLoading(cancel, name)

  if (current.data) {
    return <Areas tenant={tenant} />
  }

  if (current.data === null) {
    return (
      <WithoutAreas tenant={tenant}>
        <AvailableWorkspace tenant={tenant} onUnavailable={reloadPermissions}>
          <Outlet />
        </AvailableWorkspace>
      </WithoutAreas>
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

  return hasFailed ? state : <WithoutAreas tenant={tenant}>{state}</WithoutAreas>
}

export function WorkspaceLayout() {
  // The route has the parameter, so it is always there.
  const { tenant = '' } = useParams()

  return <Workspace tenant={tenant} />
}
