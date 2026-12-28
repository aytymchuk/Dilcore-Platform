import type { ReactNode } from 'react'
import { Outlet } from 'react-router'

import { ThemeToggle } from '@/shared/theme/ThemeToggle'

import { CurrentUserMenu } from '../CurrentUserMenu'

export function AppShell({ title, children }: { title: ReactNode; children?: ReactNode }) {
  return (
    <div className="min-h-svh">
      <header className="flex h-14 items-center justify-between gap-4 border-b bg-card px-4">
        {title}
        <div className="flex items-center gap-2">
          <ThemeToggle />
          <CurrentUserMenu />
        </div>
      </header>
      <main className="mx-auto w-full max-w-7xl px-4 py-8">{children ?? <Outlet />}</main>
    </div>
  )
}
