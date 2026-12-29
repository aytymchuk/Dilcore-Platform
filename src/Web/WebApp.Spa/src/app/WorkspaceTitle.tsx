import type { ReactNode } from 'react'
import { Link } from 'react-router'

import { WorkspaceSwitcher } from './WorkspaceSwitcher'

// Where the person is: the product, the workspace and, in Admin, a mark that says so.
export function WorkspaceTitle({ tenant, mark }: { tenant: string; mark?: ReactNode }) {
  return (
    <nav aria-label="Workspace" className="flex min-w-0 items-center gap-1 md:gap-2">
      <Link to="/" className="hidden font-semibold md:inline">
        Dilcore
      </Link>
      <span className="hidden text-muted-foreground md:inline">/</span>
      <WorkspaceSwitcher tenant={tenant} />
      {mark}
    </nav>
  )
}
