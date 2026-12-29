import type { ReactNode } from 'react'

import { ThemeToggle } from '@/shared/theme/ThemeToggle'

import { CurrentUserMenu } from '../CurrentUserMenu'

export function AppShell({ title, children }: { title: ReactNode; children: ReactNode }) {
  return (
    <div className="flex min-h-svh flex-col">
      <header className="flex h-14 items-center justify-between gap-4 border-b bg-card px-4">
        {title}
        <div className="flex items-center gap-2">
          <ThemeToggle />
          <CurrentUserMenu />
        </div>
      </header>
      {/* A column, so that a page can put its content in the middle. */}
      <main className="mx-auto flex w-full max-w-7xl flex-1 flex-col px-4 py-8">{children}</main>
    </div>
  )
}
