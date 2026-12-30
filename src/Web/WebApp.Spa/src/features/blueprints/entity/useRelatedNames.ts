import { isRefused } from '@/shared/data/RequestError'
import { useRequestQuery } from '@/shared/data/useRequest'

import { type Entity, getEntity } from './entity'

type Options = {
  workspace: string
  entity: Entity
  otherId: string
  // The side of the other entity that is being changed, whose name is not in the way.
  except?: string | null
}

// The names that the other entity of a relationship uses, as read from it. Until it has arrived, or
// when it cannot be read, only those of the relationships with this entity are known. The API stays
// the judge.
export function useRelatedNames({ workspace, entity, otherId, except }: Options) {
  const related = useRequestQuery(getEntity, { workspace, id: otherId })
  const theirs = isRefused(related.error) ? undefined : related.data?.relationships
  if (theirs) {
    const others = theirs.filter(({ schemaName }) => schemaName !== except)

    return others.flatMap(({ name }) => name ?? [])
  }

  const fromHere = entity.relationships.filter(
    (side) => side.entityId === otherId && side.reverseSchemaName !== except,
  )

  return fromHere.flatMap(({ reverseName }) => reverseName ?? [])
}
