import { cn } from 'cn'
import type { ComponentProps, MouseEvent, ReactNode } from 'react'

import { Spinner } from '@/shared/loading/Spinner'
import { Button } from '@/shared/ui/button'

type Props = ComponentProps<typeof Button> & {
  isLoading: boolean
  loadingLabel: string
  // There is nothing to do yet. It can still be focused, so that the focus is not lost.
  isUnavailable?: boolean
}

// Both texts lie in one place, so that the button is as wide as the wider one all the time.
function Label({ isShown, children }: { isShown: boolean; children: ReactNode }) {
  const hidden = isShown ? undefined : 'invisible'

  return (
    <span
      // Hidden from screen readers too, also where the styles are not there to hide it.
      aria-hidden={isShown ? undefined : true}
      className={cn('col-start-1 row-start-1 flex items-center justify-center gap-2', hidden)}
    >
      {children}
    </span>
  )
}

// A button that spins while what it started runs. It can still be focused then, but not pressed.
export function LoadingButton({ isLoading, loadingLabel, children, ...props }: Props) {
  const { className, onClick, isUnavailable = false, ...rest } = props
  const isInert = isLoading || isUnavailable

  function click(event: MouseEvent<HTMLButtonElement>) {
    if (isInert) {
      event.preventDefault()
      return
    }

    onClick?.(event)
  }

  return (
    <>
      <Button
        {...rest}
        aria-disabled={isInert || undefined}
        className={cn(isInert && 'cursor-default', isUnavailable && 'opacity-50', className)}
        onClick={click}
      >
        <span className="grid">
          <Label isShown={!isLoading}>{children}</Label>
          <Label isShown={isLoading}>
            <Spinner />
            {loadingLabel}
          </Label>
        </span>
      </Button>
      {/* Always there, so that screen readers hear that it has started. */}
      <span role="status" className="sr-only">
        {isLoading ? loadingLabel : ''}
      </span>
    </>
  )
}
