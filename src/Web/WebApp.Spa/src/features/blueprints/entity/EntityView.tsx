import { useEffect, useState } from 'react'

import { LeaveGuard } from '@/shared/forms/LeaveGuard'

import type { Entity } from './entity'
import { EntityHeader } from './EntityHeader'
import { FieldsSection } from './FieldsSection'
import type { PageProps } from './pageProps'
import { ReadOnlySettings } from './ReadOnlySettings'
import { RelationshipsSection } from './RelationshipsSection'
import type { Section } from './sections'
import { SettingsSection } from './SettingsSection'
import { type FieldsDraft, useFieldsDraft } from './useFieldsDraft'

type Props = PageProps & {
  entity: Entity
  section: Section
  reload: () => Promise<{ data?: Entity; error: Error | null }>
  isReloading: boolean
}

type ContentProps = Props & { fields: FieldsDraft; onSettingsDirty: (isDirty: boolean) => void }

function SectionContent(props: ContentProps) {
  const { section, entity, isViewOnly, onSettingsDirty } = props
  if (section === 'fields') {
    return <FieldsSection {...props} />
  }

  if (section === 'relationships') {
    return <RelationshipsSection {...props} />
  }

  if (isViewOnly) {
    return <ReadOnlySettings entity={entity} />
  }

  return <SettingsSection {...props} onDirtyChange={onSettingsDirty} />
}

// What is typed is kept here, above the sections, and asked about before the entity is left.
function useUnsaved({ tenant, entity, onChanged, onDeleted }: Props) {
  const fields = useFieldsDraft({ workspace: tenant, latest: entity, onChanged })
  const [isSettingsDirty, setSettingsDirty] = useState(false)
  const [isDeleted, setDeleted] = useState(false)

  // Left after the next render, when nothing asks to keep what was typed any more.
  useEffect(() => {
    if (isDeleted) {
      onDeleted()
    }
  }, [isDeleted, onDeleted])

  return { fields, isSettingsDirty, setSettingsDirty, isDeleted, setDeleted }
}

export function EntityView(props: Props) {
  const { entity, listPath, isViewOnly } = props
  const unsaved = useUnsaved(props)
  const { fields, isDeleted } = unsaved

  return (
    <div className="flex flex-1 flex-col gap-6">
      <EntityHeader entity={entity} listPath={listPath} isViewOnly={isViewOnly} />
      <SectionContent
        {...props}
        fields={fields}
        onDeleted={() => unsaved.setDeleted(true)}
        onSettingsDirty={unsaved.setSettingsDirty}
      />
      <LeaveGuard
        isDirty={unsaved.isSettingsDirty && isDeleted === false}
        kept={{
          isDirty: fields.isDirty && isDeleted === false,
          within: `${listPath}/${entity.id}`,
        }}
      />
    </div>
  )
}
