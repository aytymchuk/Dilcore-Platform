import { Dialog, DialogContent } from '@/shared/ui/dialog'

import { ConnectForm } from './ConnectForm'
import type { Entity } from './entity'
import { ManyNamesForm } from './ManyNamesForm'
import { NamesForm } from './NamesForm'
import { type Adding, useAddRelationship } from './useAddRelationship'

type Props = {
  workspace: string
  entity: Entity
  listPath: string
  onChanged: () => void
  onClose: () => void
  // Gives the focus back to what opened the popup.
  onCloseAutoFocus: (event: Event) => void
}

function Step({ adding }: { adding: Adding }) {
  const { step, other, type } = adding
  const isNaming = step === 'names' && other !== undefined && type !== undefined
  if (isNaming) {
    return type === 'ManyToMany' ? (
      <ManyNamesForm adding={adding} other={other} />
    ) : (
      <NamesForm adding={adding} other={other} type={type} />
    )
  }

  return <ConnectForm adding={adding} />
}

// The popup that connects the entity with another one, in two steps.
export function AddRelationship({ onClose, onCloseAutoFocus, ...props }: Props) {
  const adding = useAddRelationship({ ...props, onDone: onClose })
  const { command, connect } = adding

  // While sending, the dialog can be closed only by giving up the wait.
  function close() {
    command.reset()
    connect.reset()
    onClose()
  }

  return (
    <Dialog open onOpenChange={close}>
      <DialogContent
        isLocked={command.isSending || connect.isSending}
        onCloseAutoFocus={onCloseAutoFocus}
      >
        <Step adding={adding} />
      </DialogContent>
    </Dialog>
  )
}
