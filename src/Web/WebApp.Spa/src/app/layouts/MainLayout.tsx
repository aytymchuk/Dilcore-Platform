import { Link, Outlet } from 'react-router'

import { AppShell } from './AppShell'

export function MainLayout() {
  return (
    <AppShell
      className="min-h-svh"
      title={
        <Link to="/" className="font-semibold">
          Dilcore
        </Link>
      }
    >
      {/* A column, so that a page can put its content in the middle. */}
      <main className="mx-auto flex w-full max-w-7xl flex-1 flex-col px-4 py-8">
        <Outlet />
      </main>
    </AppShell>
  )
}
