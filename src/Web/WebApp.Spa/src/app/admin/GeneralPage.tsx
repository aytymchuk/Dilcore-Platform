import { useParams } from 'react-router'

import { useRefreshTenants } from '@/features/tenancy/list'
import { GeneralSettingsPage } from '@/features/tenancy/settings'
import { useRefreshCurrentTenant } from '@/features/tenancy/workspace'

export default function GeneralPage() {
  const { tenant } = useParams()
  const refreshCurrent = useRefreshCurrentTenant()
  const refreshList = useRefreshTenants()

  // The top bar, the Admin home and the list of workspaces show the name.
  function refresh() {
    void refreshCurrent()
    void refreshList()
  }

  // A new form for each workspace, so that nothing typed moves to another one.
  return <GeneralSettingsPage key={tenant} onSaved={refresh} />
}
