import { Plus } from 'lucide-react'
import { useState } from 'react'

import { CancelButton } from '@/shared/forms/CancelButton'
import { LoadingButton } from '@/shared/forms/LoadingButton'
import { Dialog, DialogClose, DialogContent, DialogTrigger } from '@/shared/ui/dialog'

import { CreateTenantForm } from './CreateTenantForm'
import { useCreateTenantForm } from './useCreateTenantForm'

function CreateTenantActions({ isSending, canCancel }: { isSending: boolean; canCancel: boolean }) {
  // Cancel is locked with the form, until the server has taken too long.
  const isCancelLocked = isSending && !canCancel

  return (
    <>
      <DialogClose asChild>
        <CancelButton disabled={isCancelLocked} />
      </DialogClose>
      <LoadingButton type="submit" isLoading={isSending} loadingLabel="Creating">
        Create workspace
      </LoadingButton>
    </>
  )
}

function useCreateTenantDialog(onSettled: () => void) {
  const [isOpen, setOpen] = useState(false)
  const form = useCreateTenantForm({ onSuccess: close, onSettled })

  // Closing forgets what was typed.
  function close() {
    setOpen(false)
    form.reset()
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

// A card that opens the form. It fills the space it is given.
export function CreateTenant({ onSettled }: { onSettled: () => void }) {
  const { form, isOpen, changeOpen } = useCreateTenantDialog(onSettled)

  return (
    <Dialog open={isOpen} onOpenChange={changeOpen}>
      <DialogTrigger className="flex h-full w-full flex-col items-center justify-center gap-2 rounded-xl border border-dashed text-muted-foreground outline-none hover:border-primary hover:text-foreground focus-visible:ring-[3px] focus-visible:ring-ring/50">
        <Plus />
        Create workspace
      </DialogTrigger>
      <DialogContent isLocked={form.isSending}>
        <CreateTenantForm
          title="Create workspace"
          form={form}
          actions={<CreateTenantActions isSending={form.isSending} canCancel={form.canCancel} />}
        />
      </DialogContent>
    </Dialog>
  )
}
