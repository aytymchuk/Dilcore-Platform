import { useEffect, useId } from 'react'
import { type BlockerFunction, useBlocker } from 'react-router'

import { Button } from '@/shared/ui/button'
import { Dialog, DialogContent } from '@/shared/ui/dialog'

import { FormHeader } from './FormHeader'

// The browser asks in its own words.
function stopUnload(event: BeforeUnloadEvent) {
  event.preventDefault()
}

type Props = {
  isDirty: boolean
  // Changes that moving between the addresses below `within` does not lose.
  kept?: { isDirty: boolean; within: string }
}

// Asks before changes that are not saved are lost, by a link, by Back or by closing the tab.
export function LeaveGuard({ isDirty, kept }: Props) {
  const isAnyDirty = isDirty || kept?.isDirty === true
  const losesKept = (pathname: string) =>
    kept?.isDirty === true && pathname.startsWith(`${kept.within}/`) === false
  const leavesPage: BlockerFunction = ({ currentLocation, nextLocation }) =>
    currentLocation.pathname !== nextLocation.pathname &&
    (isDirty || losesKept(nextLocation.pathname))
  const blocker = useBlocker(leavesPage)
  const titleId = useId()
  const introId = useId()

  useEffect(() => {
    if (isAnyDirty) {
      window.addEventListener('beforeunload', stopUnload)
    }

    return () => window.removeEventListener('beforeunload', stopUnload)
  }, [isAnyDirty])

  return (
    <Dialog open={blocker.state === 'blocked'} onOpenChange={() => blocker.reset?.()}>
      <DialogContent>
        <FormHeader
          title="Leave without saving?"
          intro="Your changes to this page will be lost."
          titleId={titleId}
          introId={introId}
        />
        <div className="flex justify-end gap-2 px-4 py-3 md:px-6">
          <Button type="button" variant="outline" onClick={() => blocker.reset?.()}>
            Keep editing
          </Button>
          <Button type="button" onClick={() => blocker.proceed?.()}>
            Discard changes
          </Button>
        </div>
      </DialogContent>
    </Dialog>
  )
}
