import { type FormEvent, useState } from 'react'

import { CancelButton } from '@/shared/forms/CancelButton'
import { LoadingButton } from '@/shared/forms/LoadingButton'
import { LockableForm } from '@/shared/forms/LockableForm'
import { UnplacedErrors } from '@/shared/forms/UnplacedErrors'
import { Button } from '@/shared/ui/button'
import { DialogClose } from '@/shared/ui/dialog'

import type { Entity } from './entity'
import { OutdatedNotice } from './OutdatedNotice'
import { sideKeys } from './relationshipDraft'
import { type Connection, sideTitles } from './relationshipNames'
import type { Relationship } from './relationships'
import { bothSentences, textOf } from './relationshipSentences'
import { SideFields } from './SideFields'
import type { Editing } from './useEditRelationship'

type Props = {
  entity: Entity
  relationship: Relationship
  editing: Editing
  isReloading: boolean
  // The person was asked about removing the relationship and kept it.
  isKept: boolean
  onAskRemove: () => void
}

const placed = Object.values(sideKeys).flatMap((keys) => Object.values(keys))

// Both names can be changed only while the other entity and its side are there.
function connectionOf({ entity, relationship }: Props): Connection | undefined {
  const { type, entityId, entityName, reverseName } = relationship
  const isWhole = entityName && reverseName

  return isWhole
    ? { entity: entity.name, other: entityName, isSelf: entityId === entity.id, type }
    : undefined
}

function Rule({ entity, other, isSelf, type }: Connection) {
  const sentences = bothSentences(type, entity, other, isSelf).map(textOf)

  return (
    <div className="grid gap-1 wrap-anywhere">
      <h3 className="text-sm font-medium">How they are connected</h3>
      <p>{[...new Set(sentences)].map((sentence) => `${sentence}.`).join(' ')}</p>
      <p className="text-[13px] text-muted-foreground">
        This stays the same once it is saved. To change it, remove this relationship and add a new
        one.
      </p>
    </div>
  )
}

function Sides({ connection, ...props }: Props & { connection: Connection }) {
  const { relationship, editing } = props
  const titles = sideTitles(connection)
  const schemaNames = {
    own: relationship.schemaName,
    reverse: relationship.reverseSchemaName ?? '',
  }

  return (
    <>
      <Rule {...connection} />
      {(['own', 'reverse'] as const).map((side, index) => (
        <div key={side} className={index > 0 ? 'border-t pt-4' : undefined}>
          <SideFields
            title={titles[index]}
            side={side}
            values={editing.values}
            errors={editing.errors}
            schemaName={{ value: schemaNames[side], isTyped: false }}
            onChange={editing.change}
          />
        </div>
      ))}
    </>
  )
}

function Actions({ editing, canChange }: { editing: Editing; canChange: boolean }) {
  const { isSending, canCancel } = editing.command

  return (
    <>
      <DialogClose asChild>
        <CancelButton className="max-md:h-11" disabled={isSending && canCancel === false} />
      </DialogClose>
      {canChange && (
        <LoadingButton
          type="submit"
          className="max-md:h-11"
          isLoading={isSending}
          isUnavailable={editing.canSave === false && isSending === false}
          loadingLabel="Saving"
        >
          Save changes
        </LoadingButton>
      )}
    </>
  )
}

function useLoading(editing: Editing) {
  const [isLoading, setLoading] = useState(false)

  async function load() {
    setLoading(true)
    await editing.loadLatest()
    setLoading(false)
  }

  return { isLoading, load: () => void load() }
}

export function EditForm(props: Props) {
  const { editing, isKept, isReloading, onAskRemove } = props
  const connection = connectionOf(props)
  const latest = useLoading(editing)
  const { isSending, canCancel } = editing.command

  function submit(event: FormEvent) {
    event.preventDefault()
    editing.submit()
  }

  return (
    <LockableForm
      title="Edit relationship"
      intro={
        connection
          ? 'Clear names on both sides help people pick the right relationship.'
          : 'The other side of this relationship is missing. You can remove it and add it again.'
      }
      onSubmit={submit}
      isLocked={isSending}
      isSlow={canCancel}
      ifCancelled="the changes may still be saved"
      actions={<Actions editing={editing} canChange={connection !== undefined} />}
    >
      {editing.isOutdated && (
        <OutdatedNotice isLoading={isReloading || latest.isLoading} onLoad={latest.load} />
      )}
      {connection && <Sides {...props} connection={connection} />}
      <UnplacedErrors errors={editing.errors} placed={placed} />
      <Button
        type="button"
        variant="link"
        className="justify-self-start px-0 text-destructive max-md:h-11"
        autoFocus={isKept}
        onClick={onAskRemove}
      >
        Remove relationship
      </Button>
    </LockableForm>
  )
}
