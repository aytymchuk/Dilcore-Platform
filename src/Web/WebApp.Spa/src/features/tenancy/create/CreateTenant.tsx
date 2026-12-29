import { Plus } from 'lucide-react'

import { CancelButton } from '@/shared/forms/CancelButton'
import { LoadingButton } from '@/shared/forms/LoadingButton'
import { LockableForm } from '@/shared/forms/LockableForm'
import { Dialog, DialogClose, DialogContent, DialogTrigger } from '@/shared/ui/dialog'

import { CreateTenantFields } from './CreateTenantFields'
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

const title = 'Create workspace'
const intro =
  'A workspace keeps your data, pages and team in one place. Name it after your company or project.'

// A card that opens the form. It fills the space it is given.
export function CreateTenant({ onSettled }: { onSettled: () => void }) {
  const form = useCreateTenantForm(onSettled)

  return (
    <Dialog open={form.isOpen} onOpenChange={form.changeOpen}>
      <DialogTrigger className="flex h-full w-full flex-col items-center justify-center gap-2 rounded-xl border border-dashed text-muted-foreground outline-none hover:border-primary hover:text-foreground focus-visible:ring-[3px] focus-visible:ring-ring/50">
        <Plus />
        Create workspace
      </DialogTrigger>
      <DialogContent isLocked={form.isSending}>
        <LockableForm
          title={title}
          intro={intro}
          onSubmit={form.submit}
          isLocked={form.isSending}
          isSlow={form.canCancel}
          ifCancelled="the workspace may still be created"
          actions={<CreateTenantActions isSending={form.isSending} canCancel={form.canCancel} />}
        >
          <CreateTenantFields values={form.values} errors={form.errors} change={form.change} />
        </LockableForm>
      </DialogContent>
    </Dialog>
  )
}
