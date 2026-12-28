import { Outlet } from 'react-router'

import { QueryState } from '@/shared/states/QueryState'

import { useSession } from './useSession'

// A layout route: the pages below it are shown to signed-in users only.
export function RequireSession() {
  const session = useSession()

  return <QueryState query={session}>{() => <Outlet />}</QueryState>
}
