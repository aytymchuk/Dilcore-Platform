import { cn } from 'cn'
import type { ComponentProps, MouseEvent, ReactNode } from 'react'

import { Spinner } from '@/shared/loading/Spinner'
import { Button } from '@/shared/ui/button'

type Props = ComponentProps<typeof Button> & { isLoading: boolean; loadingLabel: string }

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
  const { className, onClick, ...rest } = props

  function click(event: MouseEvent<HTMLButtonElement>) {
    if (isLoading) {
      event.preventDefault()
      return
    }

    onClick?.(event)
  }

  return (
    <>
      <Button
        {...rest}
        aria-disabled={isLoading || undefined}
        className={cn(isLoading && 'cursor-default', className)}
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
