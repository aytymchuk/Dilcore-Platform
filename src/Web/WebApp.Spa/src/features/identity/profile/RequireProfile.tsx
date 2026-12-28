import { Navigate, Outlet } from 'react-router'

import { isRefused } from '@/shared/data/RequestError'
import { QueryState } from '@/shared/states/QueryState'

import { useProfile } from './useProfile'

// A layout route: the pages below it are shown to registered users only.
export function RequireProfile() {
  const profile = useProfile()

  // A known answer stays on screen, also when refreshing it fails.
  const needsState = profile.data === undefined || isRefused(profile.error)
  if (needsState) {
    return <QueryState query={profile}>{() => null}</QueryState>
  }

  if (profile.data === null) {
    return <Navigate to="/register" replace />
  }

  return <Outlet />
}
