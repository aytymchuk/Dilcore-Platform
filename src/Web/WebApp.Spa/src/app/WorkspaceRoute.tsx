import { useParams } from 'react-router'

import { WorkspacePage } from '@/features/tenancy/workspace'

export function WorkspaceRoute() {
  // The route has the parameter, so it is always there.
  const { tenant = '' } = useParams()

  return <WorkspacePage tenant={tenant} />
}
