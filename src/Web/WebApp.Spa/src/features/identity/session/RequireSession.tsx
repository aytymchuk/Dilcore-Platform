import { Outlet } from 'react-router'

import { notOpened } from '@/shared/loading/notOpened'
import { renderScreenLoading } from '@/shared/loading/renderScreenLoading'
import { QueryState } from '@/shared/states/QueryState'
import { WholeScreen } from '@/shared/states/WholeScreen'

import { useSession } from './useSession'

// A layout route: the pages below it are shown to signed-in users only.
export function RequireSession() {
  const session = useSession()

  return (
    <QueryState
      query={session}
      loading={renderScreenLoading}
      Frame={WholeScreen}
      errorTitle={notOpened()}
    >
      {() => <Outlet />}
    </QueryState>
  )
}
