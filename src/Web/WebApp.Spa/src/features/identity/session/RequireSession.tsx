import { Outlet } from 'react-router'

import { ScreenLoading } from '@/shared/loading/ScreenLoading'
import { QueryState } from '@/shared/states/QueryState'
import { WholeScreen } from '@/shared/states/WholeScreen'

import { useSession } from './useSession'

// A layout route: the pages below it are shown to signed-in users only.
export function RequireSession() {
  const session = useSession()

  return (
    <QueryState query={session} Loading={ScreenLoading} Frame={WholeScreen}>
      {() => <Outlet />}
    </QueryState>
  )
}
