import { Plus } from 'lucide-react'

import { Button } from '@/shared/ui/button'
import {
  Dialog,
  DialogClose,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
  DialogTrigger,
} from '@/shared/ui/dialog'

import { CreateTenantFields } from './CreateTenantFields'
import { useCreateTenantForm } from './useCreateTenantForm'

// A card that opens the form. It fills the space it is given.
export function CreateTenant({ onSettled }: { onSettled: () => void }) {
  const form = useCreateTenantForm(onSettled)

  return (
    <Dialog open={form.isOpen} onOpenChange={form.changeOpen}>
      <DialogTrigger className="flex h-full w-full flex-col items-center justify-center gap-2 rounded-xl border border-dashed text-muted-foreground outline-none hover:border-primary hover:text-foreground focus-visible:ring-[3px] focus-visible:ring-ring/50">
        <Plus />
        Create workspace
      </DialogTrigger>
      <DialogContent>
        <DialogHeader>
          <DialogTitle>Create workspace</DialogTitle>
          <DialogDescription>
            The system name is made from the name and has to be unique.
          </DialogDescription>
        </DialogHeader>
        <form noValidate onSubmit={form.submit} className="grid gap-4">
          <CreateTenantFields values={form.values} errors={form.errors} change={form.change} />
          <DialogFooter>
            <DialogClose asChild>
              <Button type="button" variant="outline">
                Cancel
              </Button>
            </DialogClose>
            <Button type="submit" disabled={form.isSending}>
              {form.isSending ? 'Creating…' : 'Create'}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  )
}
