import type { Entity } from './entity'
import { EntityHeader } from './EntityHeader'
import { FieldsSection } from './FieldsSection'
import type { PageProps } from './pageProps'
import { ReadOnlySettings } from './ReadOnlySettings'
import { RelationshipsSection } from './RelationshipsSection'
import type { Section } from './sections'
import { SettingsSection } from './SettingsSection'

type Props = PageProps & {
  entity: Entity
  section: Section
  reload: () => Promise<{ data?: Entity; error: Error | null }>
  isReloading: boolean
}

function SectionContent(props: Props) {
  const { section, entity, isViewOnly } = props
  if (section === 'fields') {
    return <FieldsSection entity={entity} isViewOnly={isViewOnly} />
  }

  if (section === 'relationships') {
    return <RelationshipsSection />
  }

  if (isViewOnly) {
    return <ReadOnlySettings entity={entity} />
  }

  return <SettingsSection {...props} />
}

export function EntityView(props: Props) {
  const { entity, listPath, isViewOnly } = props

  return (
    <div className="flex flex-col gap-6">
      <EntityHeader entity={entity} listPath={listPath} isViewOnly={isViewOnly} />
      <SectionContent {...props} />
    </div>
  )
}
