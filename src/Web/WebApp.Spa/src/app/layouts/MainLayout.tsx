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
      <main className="mx-auto w-full max-w-7xl px-4 py-8">
        <Outlet />
      </main>
    </AppShell>
  )
}
