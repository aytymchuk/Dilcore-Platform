import { cn } from 'cn'

import { serverIsWaking, takesAMinute } from '@/shared/loading/wakingUp'

type Props = { isSlow: boolean; ifCancelled: string; className?: string }

export function SlowNote({ isSlow, ifCancelled, className }: Props) {
  return (
    // Always there, so that screen readers hear it. Empty, it takes no room in the form.
    <div role="status" className={cn('empty:absolute', className)}>
      {isSlow && (
        <p className="rounded-md border bg-primary/10 p-3">
          {serverIsWaking} {takesAMinute} If you cancel, {ifCancelled}.
        </p>
      )}
    </div>
  )
}
