import { useState } from 'react'

import { useSendCommand } from '@/shared/forms/useSendCommand'

import { blockersOf, deleteEntity, type Entity } from './entity'

type Options = { workspace: string; entity: Entity; onSuccess: () => void }

export function useDeletion({ workspace, entity, onSuccess }: Options) {
  const [isOpen, setOpen] = useState(false)
  const [isAgreed, setAgreed] = useState(false)
  const command = useSendCommand(deleteEntity, {
    successMessage: 'Entity deleted',
    successDetail: () => entity.name,
    onSuccess,
  })

  function close() {
    setOpen(false)
    setAgreed(false)
    command.reset()
  }

  // While sending, the dialog can be closed only by giving up the wait.
  function changeOpen(open: boolean) {
    if (open) {
      setOpen(true)
      return
    }

    if (command.isSending) {
      command.cancel()
    }

    close()
  }

  function confirm() {
    if (isAgreed) {
      command.send({ workspace, id: entity.id })
    }
  }

  const { isSending, canCancel, error } = command

  return {
    isOpen,
    isAgreed,
    setAgreed,
    changeOpen,
    confirm,
    blockers: blockersOf(error),
    isSending,
    canCancel,
  }
}

export type Deletion = ReturnType<typeof useDeletion>
