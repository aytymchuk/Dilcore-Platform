import { Link, Outlet } from 'react-router'

import { AppShell } from './AppShell'

export function MainLayout() {
  return (
    <AppShell
      title={
        <Link to="/" className="font-semibold">
          Dilcore
        </Link>
      }
    >
      <Outlet />
    </AppShell>
  )
}
