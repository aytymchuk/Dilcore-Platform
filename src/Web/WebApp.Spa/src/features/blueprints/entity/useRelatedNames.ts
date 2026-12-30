import { useRequestQuery } from '@/shared/data/useRequest'

import { type Entity, getEntity } from './entity'

type Options = {
  workspace: string
  entity: Entity
  otherId: string
  // The side of the other entity that is being changed, whose name is not in the way.
  except?: string | null
}

// The names that the other entity of a relationship uses. Until it has arrived, or when it cannot
// be read, only those of the relationships with this entity are known. The API stays the judge.
export function useRelatedNames({ workspace, entity, otherId, except }: Options) {
  const related = useRequestQuery(getEntity, { workspace, id: otherId })
  const theirs = related.data?.relationships.filter(({ schemaName }) => schemaName !== except)
  const fromHere = entity.relationships.filter(
    (side) => side.entityId === otherId && side.reverseSchemaName !== except,
  )

  return [
    ...(theirs ?? []).flatMap(({ name }) => name ?? []),
    ...fromHere.flatMap(({ reverseName }) => reverseName ?? []),
  ]
}
