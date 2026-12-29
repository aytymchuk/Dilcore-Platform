import { useEffect, useId } from 'react'
import { type BlockerFunction, useBlocker } from 'react-router'

import { Button } from '@/shared/ui/button'
import { Dialog, DialogContent } from '@/shared/ui/dialog'

import { FormHeader } from './FormHeader'

// The browser asks in its own words.
function stopUnload(event: BeforeUnloadEvent) {
  event.preventDefault()
}

// Asks before changes that are not saved are lost, by a link, by Back or by closing the tab.
export function LeaveGuard({ isDirty }: { isDirty: boolean }) {
  const leavesPage: BlockerFunction = ({ currentLocation, nextLocation }) =>
    isDirty && currentLocation.pathname !== nextLocation.pathname
  const blocker = useBlocker(leavesPage)
  const titleId = useId()
  const introId = useId()

  useEffect(() => {
    if (isDirty) {
      window.addEventListener('beforeunload', stopUnload)
    }

    return () => window.removeEventListener('beforeunload', stopUnload)
  }, [isDirty])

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
