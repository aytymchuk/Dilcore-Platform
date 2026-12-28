import { useState } from 'react'

import { Button } from '@/shared/ui/button'

import { useIsSlow } from './useIsSlow'

export const productName = 'Dilcore'

// One run of the line, in milliseconds, as in global.css.
const lineRun = 1200

function MovingLine() {
  // Starts where a line that had been moving since the page was opened would be.
  const [delay] = useState(() => -(performance.now() % lineRun))

  return (
    <div aria-hidden className="h-0.5 w-48 overflow-hidden rounded-full bg-border">
      <div
        data-slot="loader-line"
        className="h-full w-1/3 bg-primary motion-safe:animate-loader-line motion-reduce:mx-auto"
        style={{ animationDelay: `${delay}ms` }}
      />
    </div>
  )
}

function SlowNotice({ onCancel }: { onCancel?: () => void }) {
  return (
    <>
      <p className="text-muted-foreground">Waking up the server, this can take a minute.</p>
      {onCancel && (
        <Button variant="outline" onClick={onCancel}>
          Cancel
        </Button>
      )}
    </>
  )
}

type Props = { title?: string; since?: number; onCancel?: () => void }

export function FullScreenLoader({ title = productName, since, onCancel }: Props) {
  const isSlow = useIsSlow(since)

  return (
    <div
      data-slot="full-screen-loader"
      className="fixed inset-0 z-50 flex flex-col items-center justify-center gap-4 bg-background px-4 text-center"
    >
      <span className="sr-only">Loading</span>
      <p className="max-w-full text-2xl font-semibold break-words">{title}</p>
      <MovingLine />
      <p className="hidden text-muted-foreground motion-reduce:block">Loading…</p>
      {isSlow && <SlowNotice onCancel={onCancel} />}
    </div>
  )
}
