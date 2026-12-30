import { useState } from 'react'

import { Dialog, DialogContent } from '@/shared/ui/dialog'

import { EditForm } from './EditForm'
import { ConfirmRemoval } from './RemoveRelationship'
import { type EditOptions, useEditRelationship } from './useEditRelationship'
import { useRemoval } from './useRemoval'

type Props = EditOptions & {
  isReloading: boolean
  // Gives the focus back to what opened the popup.
  onCloseAutoFocus: (event: Event) => void
}

function useEditDialog(props: Props) {
  const [answer, setAnswer] = useState<'asked' | 'kept'>()
  const editing = useEditRelationship(props)
  const removal = useRemoval({ ...props, onRemoved: props.onClose })

  function keep() {
    removal.reset()
    setAnswer('kept')
  }

  // While sending, the dialog can be closed only by giving up the wait.
  function close() {
    if (editing.command.isSending) {
      editing.command.cancel()
    }

    editing.command.reset()
    props.onClose()
  }

  return { answer, askRemove: () => setAnswer('asked'), keep, close, editing, removal }
}

// The popup that renames a relationship on both sides, or removes it.
export function EditRelationship(props: Props) {
  const { answer, askRemove, keep, close, editing, removal } = useEditDialog(props)
  const isRemoving = answer === 'asked'
  const isLocked = editing.command.isSending || removal.command.isSending

  // Escape in the question goes back to the relationship, with what was typed.
  return (
    <Dialog open onOpenChange={isRemoving ? keep : close}>
      <DialogContent isLocked={isLocked} onCloseAutoFocus={props.onCloseAutoFocus}>
        {isRemoving ? (
          <ConfirmRemoval {...props} removal={removal} onKeep={keep} />
        ) : (
          <EditForm
            {...props}
            editing={editing}
            isKept={answer === 'kept'}
            onAskRemove={askRemove}
          />
        )}
      </DialogContent>
    </Dialog>
  )
}
