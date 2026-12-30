import type { FormEvent } from 'react'

import { isRefused } from '@/shared/data/RequestError'
import { useRequestQuery } from '@/shared/data/useRequest'
import { CancelButton } from '@/shared/forms/CancelButton'
import { LoadingButton } from '@/shared/forms/LoadingButton'
import { LockableForm } from '@/shared/forms/LockableForm'
import { Button } from '@/shared/ui/button'

import { Agreement } from './Agreement'
import { type Entity, getEntity } from './entity'
import { alsoLose } from './inherited'
import type { Relationship } from './relationships'
import type { Removal } from './useRemoval'

type Props = {
  workspace: string
  entity: Entity
  relationship: Relationship
  removal: Removal
  onKeep: () => void
}

// Who is based on the other entity, and so loses the side it has there.
function useTheirsLost({ entity, relationship, workspace }: Props) {
  const { entityId: id, reverseName } = relationship
  const { data, error } = useRequestQuery(getEntity, { workspace, id })
  const isUnknown = data === undefined || isRefused(error)
  const isElsewhere = id !== entity.id && Boolean(reverseName)
  if (isUnknown || isElsewhere === false) {
    return ''
  }

  return alsoLose(data, reverseName ?? '')
}

function whatGoes(owner: Entity, relationship: Relationship) {
  const { name: entity, id } = owner
  const { name, schemaName, entityId, entityName, reverseName } = relationship
  const own = `${name ?? schemaName} disappears from ${entity}.`
  const other = entityId === id ? entity : entityName
  const theirs = reverseName && other ? ` ${reverseName} also disappears from ${other}.` : ''

  return `${own}${theirs} Projections that use this relationship stop working.${alsoLose(owner)}`
}

// Without a second side there is only one thing to remove.
function confirmLabel({ id }: Entity, { entityId, reverseName }: Relationship) {
  const isHalf = !reverseName
  if (isHalf) {
    return 'Remove relationship'
  }

  return entityId === id ? 'Remove both sides' : 'Remove from both entities'
}

function Actions({ entity, relationship, removal, onKeep }: Props) {
  const { isSending, canCancel, cancel } = removal.command

  return (
    <>
      <Button
        type="button"
        variant="outline"
        className="max-md:h-11"
        autoFocus
        disabled={isSending && canCancel === false}
        onClick={onKeep}
      >
        Keep relationship
      </Button>
      {canCancel && <CancelButton className="max-md:h-11" onClick={cancel} />}
      <LoadingButton
        type="submit"
        variant="destructive"
        className="min-w-0 max-md:h-11"
        isLoading={isSending}
        isUnavailable={removal.isAgreed === false && isSending === false}
        loadingLabel="Removing"
      >
        {confirmLabel(entity, relationship)}
      </LoadingButton>
    </>
  )
}

// The question before a relationship is removed from both entities.
export function ConfirmRemoval(props: Props) {
  const { entity, relationship, removal } = props
  const { isSending, canCancel } = removal.command
  const theirsLost = useTheirsLost(props)

  function submit(event: FormEvent) {
    event.preventDefault()
    removal.confirm()
  }

  return (
    <LockableForm
      title={`Remove ${relationship.name ?? relationship.schemaName}?`}
      intro={`${whatGoes(entity, relationship)}${theirsLost}`}
      onSubmit={submit}
      isLocked={isSending}
      isSlow={canCancel}
      ifCancelled="the relationship may still be removed"
      actions={<Actions {...props} />}
    >
      <Agreement isAgreed={removal.isAgreed} onChange={removal.setAgreed} />
    </LockableForm>
  )
}
