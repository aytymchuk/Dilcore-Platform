import { Navigate, Outlet } from 'react-router'

import { QueryState } from '@/shared/states/QueryState'

import { useProfile } from './useProfile'

// A layout route: registered users have nothing to do on the pages below it.
export function RequireNoProfile() {
  const profile = useProfile()

  // A known answer keeps the form and its input, also when refreshing it fails.
  if (profile.data === undefined) {
    return <QueryState query={profile}>{() => null}</QueryState>
  }

  if (profile.data === null) {
    return <Outlet />
  }

  return <Navigate to="/" replace />
}
