import { ArrowLeft, SlidersVertical } from 'lucide-react'
import { Link } from 'react-router'

import { Button } from '@/shared/ui/button'

import { workspaceAddress } from './areaMenus'
import { useArea } from './useArea'

const size = 'h-11 md:h-9'

function BackToApp({ tenant }: { tenant: string }) {
  return (
    <Button asChild variant="outline" className={size}>
      <Link to={workspaceAddress(tenant)}>
        <ArrowLeft />
        Back to app
      </Link>
    </Button>
  )
}

// A phone has room for one word, and the accessible name stays whole.
function ManageWorkspace({ tenant }: { tenant: string }) {
  return (
    <Button asChild variant="outline" className={size}>
      <Link to={`${workspaceAddress(tenant)}/admin`} aria-label="Manage workspace">
        <SlidersVertical />
        <span>
          Manage<span className="hidden md:inline"> workspace</span>
        </span>
      </Link>
    </Button>
  )
}

export function AreaSwitch({ tenant }: { tenant: string }) {
  const { isAdmin, canManage } = useArea()
  if (canManage) {
    return isAdmin ? <BackToApp tenant={tenant} /> : <ManageWorkspace tenant={tenant} />
  }

  return null
}
