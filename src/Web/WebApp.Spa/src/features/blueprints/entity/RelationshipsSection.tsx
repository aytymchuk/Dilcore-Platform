import { Plus } from 'lucide-react'
import { useRef } from 'react'

import { FirstStep } from '@/shared/states/FirstStep'
import { Button } from '@/shared/ui/button'

import { AddRelationship } from './AddRelationship'
import { ChangedOn } from './ChangedOn'
import { EditRelationship } from './EditRelationship'
import type { Entity } from './entity'
import { RelationshipRow } from './RelationshipRow'
import { usePopup } from './usePopup'

type Props = {
  tenant: string
  entity: Entity
  listPath: string
  isViewOnly: boolean
  onChanged: () => void
  // Asks the server for the entity again.
  reload: () => Promise<{ data?: Entity; error: Error | null }>
  isReloading: boolean
}

type Popup = { kind: 'add' } | { kind: 'edit'; schemaName: string }

type Opened = ReturnType<typeof usePopup<Popup>>

function AddButton({ onClick, isShort }: { onClick: () => void; isShort?: boolean }) {
  return (
    <Button
      type="button"
      variant={isShort ? 'outline' : 'default'}
      className="max-md:h-11"
      data-add-relationship
      onClick={onClick}
    >
      <Plus aria-hidden="true" />
      {/* The head of the list has less room on a phone. */}
      <span>
        Add<span className={isShort ? 'max-md:sr-only' : undefined}> relationship</span>
      </span>
    </Button>
  )
}

type ListProps = Props & { popup: Opened }

// Below its own relationships, those of the bases, which are changed there.
function InheritedRows({ entity, listPath }: Props) {
  return entity.bases.flatMap((base) =>
    base.relationships.map((relationship) => (
      <RelationshipRow
        key={`${base.id}:${relationship.schemaName}`}
        entity={base}
        from={base.name}
        relationship={relationship}
        listPath={listPath}
      />
    )),
  )
}

function OwnRows({ entity, listPath, isViewOnly, popup }: ListProps) {
  return entity.relationships.map((relationship) => (
    <RelationshipRow
      key={relationship.schemaName}
      entity={entity}
      relationship={relationship}
      listPath={listPath}
      onEdit={
        isViewOnly
          ? undefined
          : () => popup.open({ kind: 'edit', schemaName: relationship.schemaName })
      }
    />
  ))
}

function List(props: ListProps) {
  const { entity, listPath, isViewOnly, popup } = props
  const add = () => popup.open({ kind: 'add' })
  const hasNone = [entity, ...entity.bases].every(({ relationships }) => relationships.length === 0)
  if (hasNone) {
    return (
      <FirstStep
        isSection
        title={`Connect ${entity.name} to other entities`}
        description="Relationships let people see connected records together."
        action={isViewOnly ? undefined : <AddButton onClick={add} />}
      />
    )
  }

  return (
    <>
      <div className="flex items-center justify-between gap-3">
        <h2 className="text-lg font-semibold">Relationships</h2>
        {isViewOnly === false && <AddButton isShort onClick={add} />}
      </div>
      <ul className="border-t">
        <OwnRows {...props} />
        <InheritedRows {...props} />
      </ul>
      <ChangedOn bases={entity.bases} listPath={listPath} section="relationships" />
    </>
  )
}

function Popups({ popup, ...props }: Props & { popup: Opened }) {
  const { tenant: workspace, entity } = props
  const shared = { ...props, workspace, onClose: popup.close, onCloseAutoFocus: popup.giveBack }
  const opened = popup.popup
  if (opened?.kind === 'add') {
    return <AddRelationship {...shared} />
  }

  const relationship = entity.relationships.find(
    ({ schemaName }) => schemaName === opened?.schemaName,
  )

  return relationship ? <EditRelationship {...shared} relationship={relationship} /> : null
}

// What the entity is connected to, and the popups that change that.
export function RelationshipsSection(props: Props) {
  const container = useRef<HTMLDivElement>(null)
  const popup = usePopup<Popup>(container, '[data-add-relationship]')

  return (
    <div ref={container} className="flex flex-1 flex-col gap-4">
      <List {...props} popup={popup} />
      {popup.popup && <Popups {...props} popup={popup} />}
    </div>
  )
}
