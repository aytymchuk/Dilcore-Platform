import { Button } from '@/shared/ui/button'
import { Dialog, DialogContent, DialogTrigger } from '@/shared/ui/dialog'

import { BlockedDeletion } from './BlockedDeletion'
import { ConfirmDeletion } from './ConfirmDeletion'
import type { Entity } from './entity'
import { useDeletion } from './useDeletion'

type Props = { workspace: string; entity: Entity; listPath: string; onDeleted: () => void }

export function DeleteEntity({ workspace, entity, listPath, onDeleted }: Props) {
  const deletion = useDeletion({ workspace, entity, onSuccess: onDeleted })

  return (
    <div className="grid max-w-[560px] grid-cols-1 justify-items-start gap-2 border-t pt-6">
      <h2 className="text-lg font-semibold">Delete this entity</h2>
      <p className="text-muted-foreground">
        Only possible when nothing else uses it. It cannot be undone.
      </p>
      <Dialog open={deletion.isOpen} onOpenChange={deletion.changeOpen}>
        <DialogTrigger asChild>
          <Button variant="outline" className="max-w-full text-destructive max-md:h-11">
            <span className="truncate">Delete {entity.name}</span>
          </Button>
        </DialogTrigger>
        <DialogContent isLocked={deletion.isSending}>
          {deletion.blockers ? (
            <BlockedDeletion entity={entity} listPath={listPath} blockers={deletion.blockers} />
          ) : (
            <ConfirmDeletion entity={entity} deletion={deletion} />
          )}
        </DialogContent>
      </Dialog>
    </div>
  )
}
