import { useRequestQuery } from '@/shared/data/useRequest'
import { isRefused } from '@/shared/data/RequestError'
import { QueryState } from '@/shared/states/QueryState'

import { GeneralSettingsForm } from './GeneralSettingsForm'
import { getWorkspaceSettings } from './workspaceSettings'

export function GeneralSettingsPage({ onSaved }: { onSaved: () => void }) {
  const settings = useRequestQuery(getWorkspaceSettings, undefined)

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
