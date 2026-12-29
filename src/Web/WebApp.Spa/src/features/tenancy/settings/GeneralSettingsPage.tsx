import { useRequestQuery } from '@/shared/data/useRequest'
import { isRefused } from '@/shared/data/RequestError'
import { useServices } from '@/shared/di/ServicesProvider'
import { QueryState } from '@/shared/states/QueryState'

import { GeneralSettingsForm } from './GeneralSettingsForm'
import { getWorkspaceSettings } from './workspaceSettings'

export function GeneralSettingsPage({ onSaved }: { onSaved: () => void }) {
  const { getTenant } = useServices()
  const settings = useRequestQuery(getWorkspaceSettings, getTenant() ?? '')

  // Once shown, the form stays also when asking again fails, so that nothing typed is lost.
  if (settings.data && isRefused(settings.error) === false) {
    return (
      <GeneralSettingsForm
        latest={settings.data}
        reload={() => settings.refetch()}
        isReloading={settings.isFetching}
        onSaved={onSaved}
      />
    )
  }

  return <QueryState query={settings}>{() => null}</QueryState>
}
