import { cn } from 'cn'
import type { ReactNode } from 'react'

import { CurrentUserMenu } from '../CurrentUserMenu'

type Props = {
  title: ReactNode
  // What stands before the account button.
  actions?: ReactNode
  className?: string
  children: ReactNode
}

export function AppShell({ title, actions, className, children }: Props) {
  return (
    <div className={cn('flex flex-col', className)}>
      <header className="flex h-14 shrink-0 items-center justify-between gap-2 border-b bg-card px-3 md:gap-4 md:px-4">
        {title}
        <div className="flex shrink-0 items-center gap-2">
          {actions}
          <CurrentUserMenu />
        </div>
      </header>
      {children}
    </div>
  )
}
