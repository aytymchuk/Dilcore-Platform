import { isRefused } from '@/shared/data/RequestError'
import { useRequestQuery } from '@/shared/data/useRequest'

import { type Entity, getEntity } from './entity'
import { alsoLose } from './inherited'
import type { Relationship } from './relationships'

type Options = { workspace: string; entity: Entity; relationship: Relationship }

// Who is based on the other entity, and so loses the side it has there. `unknown` says what to
// tell while that entity has not been read.
export function useTheirsLost({ workspace, entity, relationship }: Options) {
  const { entityId: id, entityName, reverseName } = relationship
  const { data, error, isPending, refetch } = useRequestQuery(getEntity, { workspace, id })
  const hasNoOtherSide = id === entity.id || !reverseName
  if (hasNoOtherSide) {
    return { text: '' }
  }

  // What was read before is still said when reading again fails.
  const isKnown = data !== undefined && isRefused(error) === false
  const text = isKnown ? alsoLose(data, reverseName) : ''
  const isChecked = isKnown && error === null
  if (isChecked) {
    return { text }
  }

  const unknown = isPending
    ? `Checking whether anything is based on ${entityName}…`
    : `Could not check whether anything is based on ${entityName}. It would lose ${reverseName} too.`

  return { text, unknown, retry: isPending ? undefined : () => void refetch() }
}
