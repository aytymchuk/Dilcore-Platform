import type { FormEvent } from 'react'

import { LoadingButton } from '@/shared/forms/LoadingButton'
import { LockableForm } from '@/shared/forms/LockableForm'
import { Button } from '@/shared/ui/button'
import { DialogClose } from '@/shared/ui/dialog'

import { Agreement } from './Agreement'
import type { Entity } from './entity'
import type { Deletion } from './useDeletion'

type Props = { entity: Entity; deletion: Deletion }

function whatGoes({ name, fieldCount }: Entity) {
  if (fieldCount === 0) {
    return `${name} will be deleted.`
  }

  const fields = fieldCount === 1 ? '1 field' : `${fieldCount} fields`

  return `${name} and its ${fields} will be deleted.`
}

function Actions({ entity, deletion }: Props) {
  const { isAgreed, isSending, canCancel } = deletion

  return (
    <>
      <DialogClose asChild>
        <Button type="button" variant="outline" disabled={isSending && !canCancel}>
          Keep entity
        </Button>
      </DialogClose>
      <LoadingButton
        type="submit"
        variant="destructive"
        className="min-w-0"
        isLoading={isSending}
        isUnavailable={isAgreed === false && isSending === false}
        loadingLabel="Deleting"
      >
        <span className="max-w-48 truncate">Delete {entity.name}</span>
      </LoadingButton>
    </>
  )
}

export function ConfirmDeletion({ entity, deletion }: Props) {
  function submit(event: FormEvent) {
    event.preventDefault()
    deletion.confirm()
  }

  return (
    <LockableForm
      title={`Delete ${entity.name}?`}
      intro={whatGoes(entity)}
      onSubmit={submit}
      isLocked={deletion.isSending}
      isSlow={deletion.canCancel}
      ifCancelled="the entity may still be deleted"
      actions={<Actions entity={entity} deletion={deletion} />}
    >
      <Agreement isAgreed={deletion.isAgreed} onChange={deletion.setAgreed} />
    </LockableForm>
  )
}
