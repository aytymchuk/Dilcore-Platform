import { Plus } from 'lucide-react'
import { useState } from 'react'

import { CancelButton } from '@/shared/forms/CancelButton'
import { LoadingButton } from '@/shared/forms/LoadingButton'
import { LockableForm } from '@/shared/forms/LockableForm'
import { Button } from '@/shared/ui/button'
import { Dialog, DialogClose, DialogContent, DialogTrigger } from '@/shared/ui/dialog'

import { CreateEntityFields } from './CreateEntityFields'
import { type CreateEntityFormState, useCreateEntityForm } from './useCreateEntityForm'

type Props = { workspace: string; onCreated: (id: string) => void }

function Actions({ isSending, canCancel }: CreateEntityFormState) {
  // Cancel is locked with the form, until the server has taken too long.
  const isCancelLocked = isSending && !canCancel

  return (
    <>
      <DialogClose asChild>
        <CancelButton disabled={isCancelLocked} />
      </DialogClose>
      <LoadingButton type="submit" isLoading={isSending} loadingLabel="Creating">
        Create entity
      </LoadingButton>
    </>
  )
}

function useCreateDialog({ workspace, onCreated }: Props) {
  const [isOpen, setOpen] = useState(false)
  const form = useCreateEntityForm({ workspace, onSuccess: created })

  // Closing forgets what was typed.
  function close() {
    setOpen(false)
    form.reset()
  }

  function created(id: string) {
    close()
    onCreated(id)
  }

  // While sending, the dialog can be closed only by giving up the wait.
  function changeOpen(open: boolean) {
    if (open) {
      setOpen(true)
      return
    }

    if (form.isSending) {
      form.cancel()
    }

    close()
  }

  return { form, isOpen, changeOpen }
}

// The button and the popup that creates an entity.
export function CreateEntity(props: Props) {
  const { form, isOpen, changeOpen } = useCreateDialog(props)

  return (
    <Dialog open={isOpen} onOpenChange={changeOpen}>
      <DialogTrigger asChild>
        <Button className="max-md:h-11">
          <Plus />
          Create entity
        </Button>
      </DialogTrigger>
      <DialogContent isLocked={form.isSending}>
        <LockableForm
          title="Create entity"
          intro="An entity is something you keep track of, such as customers or orders. You add its fields in the next step."
          onSubmit={form.submit}
          isLocked={form.isSending}
          isSlow={form.canCancel}
          ifCancelled="the entity may still be created"
          actions={<Actions {...form} />}
        >
          <CreateEntityFields workspace={props.workspace} form={form} />
        </LockableForm>
      </DialogContent>
    </Dialog>
  )
}
