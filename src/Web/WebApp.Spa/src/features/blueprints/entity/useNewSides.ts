import { type Holder, inheritedRelationshipNames } from './inherited'
import { newSides } from './newSides'
import type { Names, Side } from './relationshipDraft'
import { type Connection, suggestedNames } from './relationshipNames'
import type { SideSchema } from './sideSchemaName'
import type { Typed } from './useTyped'

type Options = {
  connection: Connection
  // The names that this entity and the other one use.
  own: string[]
  reverse: string[]
  bases: Holder[]
  reverseBases: Holder[]
  isConnected: boolean
  typed: Typed
  error: Error | null
  schemas: Record<Side, SideSchema>
  isShared: boolean
}

// The names that each side cannot be suggested: its entity's own, and those of its bases.
function takenNames({ connection, own, reverse, bases, reverseBases, isConnected }: Options) {
  return {
    own: [...own, ...inheritedRelationshipNames(bases)],
    reverse: connection.isSelf ? [] : [...reverse, ...inheritedRelationshipNames(reverseBases)],
    isConnected,
  }
}

// The two sides of a relationship between two entities.
export function useNewSides(options: Options) {
  const { connection, own, reverse, bases, reverseBases, typed, error, schemas, isShared } = options
  const { entity, other, isSelf } = connection
  const names: Names = {
    entity,
    other,
    own,
    bases,
    ...(isSelf === false && { reverse, reverseBases }),
  }

  return newSides({
    names,
    suggested: suggestedNames(connection, takenNames(options)),
    schemas,
    isShared,
    typed,
    api: typed.apiErrors(error),
  })
}
