import { isRefused } from '@/shared/data/RequestError'
import { useRequestQuery } from '@/shared/data/useRequest'

import { alongChain, takenSchemaNames } from './inherited'
import { type Entity, getEntity } from './entity'

type Options = {
  workspace: string
  entity: Entity
  otherId: string
  // The side of the other entity that is being changed, whose name is not in the way.
  except?: string | null
}

// The names that the other entity of a relationship uses, as read from it, and along its chain. Until it
// has arrived, or when it cannot be read, only the names of the relationships with this entity are
// known. The API stays the judge.
export function useRelatedNames({ workspace, entity, otherId, except }: Options) {
  const related = useRequestQuery(getEntity, { workspace, id: otherId })
  const data = isRefused(related.error) ? undefined : related.data
  if (data) {
    const others = data.relationships.filter(({ schemaName }) => schemaName !== except)

    return {
      names: others.flatMap(({ name }) => name ?? []),
      bases: alongChain(data),
      schemaName: data.schemaName,
      taken: takenSchemaNames(data),
    }
  }

  const fromHere = entity.relationships.filter(
    (side) => side.entityId === otherId && side.reverseSchemaName !== except,
  )

  return {
    names: fromHere.flatMap(({ reverseName }) => reverseName ?? []),
    bases: [],
    schemaName: undefined,
    taken: [],
  }
}
