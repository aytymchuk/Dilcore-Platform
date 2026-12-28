import { useState } from 'react'

import { Button } from '@/shared/ui/button'

import { productName } from './productName'
import { useIsSlow } from './useIsSlow'
import { serverIsWaking, takesAMinute } from './wakingUp'

// One run of the line, in milliseconds, as in global.css.
const lineRun = 1400

function MovingLine() {
  // Starts where a line that had been moving since the page was opened would be.
  const [delay] = useState(() => -(performance.now() % lineRun))

  return (
    <div aria-hidden className="h-0.5 w-full overflow-hidden rounded-full bg-border">
      <div
        data-slot="loader-line"
        className="h-full w-2/5 bg-primary motion-safe:animate-loader-line motion-reduce:mx-auto"
        style={{ animationDelay: `${delay}ms` }}
      />
    </div>
  )
}

function SlowNotice({ onCancel }: { onCancel?: () => void }) {
  return (
    // Below the rest and out of its flow, so that the name and the line stay where they are.
    <div className="absolute top-full left-1/2 flex w-75 -translate-x-1/2 flex-col items-center gap-4 pt-6">
      <p className="text-muted-foreground">
        {serverIsWaking}
        <br /> {takesAMinute}
      </p>
      {onCancel && (
        <Button variant="outline" onClick={onCancel}>
          Cancel
        </Button>
      )}
    </div>
  )
}

type Props = { title?: string; since?: number; onCancel?: () => void }

export function FullScreenLoader({ title = productName, since, onCancel }: Props) {
  const isSlow = useIsSlow(since)

  return (
    <div
      data-slot="full-screen-loader"
      className="fixed inset-0 z-50 flex items-center justify-center bg-background px-4 text-center"
    >
      <span className="sr-only">Loading</span>
      <div className="relative flex w-55 flex-col items-center gap-5 sm:w-60">
        <p className="max-w-full text-xl leading-7 font-semibold break-words">{title}</p>
        <MovingLine />
        <p className="hidden text-muted-foreground motion-reduce:block">Loading…</p>
        {isSlow && <SlowNotice onCancel={onCancel} />}
      </div>
    </div>
  )
}
