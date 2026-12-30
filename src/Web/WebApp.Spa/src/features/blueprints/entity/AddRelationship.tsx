import { Dialog, DialogContent } from '@/shared/ui/dialog'

import { ConnectForm } from './ConnectForm'
import type { Entity } from './entity'
import { NamesForm } from './NamesForm'
import { useAddRelationship } from './useAddRelationship'

type Props = {
  workspace: string
  entity: Entity
  onChanged: () => void
  onClose: () => void
  // Gives the focus back to what opened the popup.
  onCloseAutoFocus: (event: Event) => void
}

// The popup that connects the entity with another one, in two steps.
export function AddRelationship({ onClose, onCloseAutoFocus, ...props }: Props) {
  const adding = useAddRelationship({ ...props, onDone: onClose })
  const { step, other, type, command } = adding

  // While sending, the dialog can be closed only by giving up the wait.
  function close() {
    command.reset()
    onClose()
  }

  return (
    <Dialog open onOpenChange={close}>
      <DialogContent isLocked={command.isSending} onCloseAutoFocus={onCloseAutoFocus}>
        {step === 'names' && other && type ? (
          <NamesForm adding={adding} other={other} type={type} />
        ) : (
          <ConnectForm adding={adding} />
        )}
      </DialogContent>
    </Dialog>
  )
}
