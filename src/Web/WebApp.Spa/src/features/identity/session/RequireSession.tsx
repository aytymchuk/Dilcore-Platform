import { Outlet } from 'react-router'

import { useRequestQuery } from '@/shared/data/useRequest'
import { QueryState } from '@/shared/states/QueryState'

import { getSession } from './getSession'

// A layout route: the pages below it are shown to signed-in users only.
export function RequireSession() {
  const session = useRequestQuery(getSession, undefined, { sharedByTenants: true })

  return <QueryState query={session}>{() => <Outlet />}</QueryState>
}
