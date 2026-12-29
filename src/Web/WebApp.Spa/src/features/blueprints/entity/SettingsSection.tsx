import { useEffect, useState } from 'react'

import { LeaveGuard } from '@/shared/forms/LeaveGuard'

import { DeleteEntity } from './DeleteEntity'
import type { Entity } from './entity'
import type { PageProps } from './pageProps'
import { SettingsForm } from './SettingsForm'
import { useSettingsForm } from './useSettingsForm'

type Props = PageProps & {
  entity: Entity
  reload: () => Promise<{ data?: Entity; error: Error | null }>
  isReloading: boolean
}

export function SettingsSection(props: Props) {
  const { tenant, entity, listPath, onChanged, onDeleted, reload, isReloading } = props
  const form = useSettingsForm({ workspace: tenant, latest: entity, onChanged })
  const [isDeleted, setDeleted] = useState(false)

  // Left after the next render, when nothing asks to keep what was typed any more.
  useEffect(() => {
    if (isDeleted) {
      onDeleted()
    }
  }, [isDeleted, onDeleted])

  return (
    <>
      <SettingsForm form={form} entity={entity} reload={reload} isReloading={isReloading} />
      <DeleteEntity
        workspace={tenant}
        entity={entity}
        listPath={listPath}
        onDeleted={() => setDeleted(true)}
      />
      <LeaveGuard isDirty={form.isDirty && isDeleted === false} />
    </>
  )
}
