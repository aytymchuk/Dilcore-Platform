import { useRequestQuery } from '@/shared/data/useRequest'

import { getSession } from './getSession'

// The claims do not change within a session, so every reader shares the first answer.
export function useSession() {
  return useRequestQuery(getSession, undefined, { sharedByTenants: true, staleTime: Infinity })
}
