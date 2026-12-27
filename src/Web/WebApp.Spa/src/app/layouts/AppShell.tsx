import type { ReactNode } from 'react'
import { Outlet } from 'react-router'

import { ThemeToggle } from '@/shared/theme/ThemeToggle'

export function AppShell({ title }: { title: ReactNode }) {
  return (
    <div className="min-h-svh">
      <header className="flex h-14 items-center justify-between gap-4 border-b bg-card px-4">
        {title}
        <ThemeToggle />
      </header>
      <main className="mx-auto w-full max-w-7xl px-4 py-8">
        <Outlet />
      </main>
    </div>
  )
}
