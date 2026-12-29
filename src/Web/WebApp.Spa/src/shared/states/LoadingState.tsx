import { useEffect, useState } from 'react'

import { serverIsWaking, takesAMinute } from '@/shared/loading/wakingUp'
import { Button } from '@/shared/ui/button'
import { Skeleton } from '@/shared/ui/skeleton'

// A server that scaled to zero takes a while to answer, which is worth a word.
const slowAfter = 4000

function useIsSlow() {
  const [isSlow, setSlow] = useState(false)

  useEffect(() => {
    const timer = setTimeout(() => setSlow(true), slowAfter)
    return () => clearTimeout(timer)
  }, [])

  return isSlow
}

function SlowNotice({ onCancel }: { onCancel?: () => void }) {
  return (
    <div className="flex flex-col items-start gap-3 pt-3">
      <p className="text-muted-foreground">
        {serverIsWaking} {takesAMinute}
      </p>
      {onCancel && (
        <Button type="button" variant="outline" onClick={onCancel}>
          Cancel
        </Button>
      )}
    </div>
  )
}

export function LoadingState({ onCancel }: { onCancel?: () => void }) {
  const isSlow = useIsSlow()

  return (
    <div role="status" aria-label="Loading" className="space-y-3 py-4">
      <span className="sr-only">Loading</span>
      <Skeleton className="h-6 w-1/3" />
      <Skeleton className="h-4 w-full" />
      <Skeleton className="h-4 w-2/3" />
      {isSlow && <SlowNotice onCancel={onCancel} />}
    </div>
  )
}
