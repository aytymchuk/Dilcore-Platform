import { useParams } from 'react-router'

import { usePermissions } from '@/features/identity/permissions'
import { EntityList } from '@/features/blueprints/entities'

export default function EntitiesPage() {
  // The route has the parameter, so it is always there.
  const { tenant = '' } = useParams()
  // Admin opens only after the permissions have answered.
  const { data: granted = [] } = usePermissions()
  const isViewOnly = granted.includes('workspace.blueprints.manage') === false

  return <EntityList tenant={tenant} isViewOnly={isViewOnly} />
}
