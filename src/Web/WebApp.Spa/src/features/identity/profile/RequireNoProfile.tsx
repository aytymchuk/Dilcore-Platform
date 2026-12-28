import { Navigate, Outlet } from 'react-router'

import { isRefused } from '@/shared/data/RequestError'
import { QueryState } from '@/shared/states/QueryState'

import { useProfile } from './useProfile'

// A layout route: registered users have nothing to do on the pages below it.
export function RequireNoProfile() {
  const profile = useProfile()

  // A known answer keeps the form and its input, also when refreshing it fails.
  const needsState = profile.data === undefined || isRefused(profile.error)
  if (needsState) {
    return <QueryState query={profile}>{() => null}</QueryState>
  }

  if (profile.data === null) {
    return <Outlet />
  }

  return <Navigate to="/" replace />
}
