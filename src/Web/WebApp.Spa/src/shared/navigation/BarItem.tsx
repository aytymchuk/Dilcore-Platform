import { cn } from 'cn'
import type { LucideIcon } from 'lucide-react'
import type { ComponentProps, ReactNode } from 'react'
import { Link } from 'react-router'

// One of the equal parts of the bottom bar: an icon above a word.
export function barItemStyles(isCurrent: boolean) {
  return cn(
    'flex min-h-14 w-full flex-col items-center justify-center gap-0.5 px-1 text-xs font-medium tracking-[0.025em] outline-none focus-visible:ring-[3px] focus-visible:ring-ring focus-visible:ring-inset',
    isCurrent && 'text-primary-text',
  )
}

export function BarLabel({ icon: Icon, children }: { icon: LucideIcon; children: ReactNode }) {
  return (
    <>
      <Icon className="size-5" />
      <span className="max-w-full truncate">{children}</span>
    </>
  )
}

type LinkProps = ComponentProps<typeof Link> & { isCurrent: boolean }

export function BarLink({ isCurrent, ...props }: LinkProps) {
  return <Link className={barItemStyles(isCurrent)} {...props} />
}

type ButtonProps = ComponentProps<'button'> & { isCurrent: boolean }

export function BarButton({ isCurrent, ...props }: ButtonProps) {
  return (
    <button
      type="button"
      aria-current={isCurrent ? 'true' : undefined}
      className={barItemStyles(isCurrent)}
      {...props}
    />
  )
}
