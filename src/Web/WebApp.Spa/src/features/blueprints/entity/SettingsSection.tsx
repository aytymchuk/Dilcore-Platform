import { useEffect } from 'react'

import { DeleteEntity } from './DeleteEntity'
import type { Entity } from './entity'
import type { PageProps } from './pageProps'
import { SettingsForm } from './SettingsForm'
import { useSettingsForm } from './useSettingsForm'

type Props = PageProps & {
  entity: Entity
  reload: () => Promise<{ data?: Entity; error: Error | null }>
  isReloading: boolean
  // Says whether something typed here is not saved.
  onDirtyChange: (isDirty: boolean) => void
}

export function SettingsSection(props: Props) {
  const { tenant, entity, listPath, onChanged, onDeleted, reload, isReloading } = props
  const { onDirtyChange } = props
  const form = useSettingsForm({ workspace: tenant, latest: entity, onChanged })
  const { isDirty } = form

  // What was typed goes with the section.
  useEffect(() => {
    onDirtyChange(isDirty)

    return () => onDirtyChange(false)
  }, [isDirty, onDirtyChange])

  return (
    <>
      <SettingsForm form={form} entity={entity} reload={reload} isReloading={isReloading} />
      <DeleteEntity workspace={tenant} entity={entity} listPath={listPath} onDeleted={onDeleted} />
    </>
  )
}
