import { type Holder, inheritedRelationshipNames } from './inherited'
import { newSides } from './newSides'
import { referenceErrors } from './referenceErrors'
import { refusalErrors } from './relationshipDraft'
import { manyNames, type Pair } from './relationshipNames'
import type { NewRelationship } from './relationships'
import type { Typed } from './useTyped'

type Named = { schemaName?: string; taken: string[] }

// A side of the entity in between is named after the entity that it leads to, and one of that
// entity is a list, named after the entity in between.
function sidesOf(end: Named, between: string, taken: string[], ownTaken: string[]) {
  return {
    own: { related: end.schemaName, isMany: false, taken: ownTaken },
    reverse: { related: between, isMany: true, taken },
  }
}

type Options = {
  pair: Pair
  // The name of the entity in between, and its schema name.
  between: string
  betweenSchema: string
  // What this entity and the other one are called in the API, and what they use there.
  schemas: { entity: Named; other: Named }
  // To itself, or to a base or a derived entity: a name of this entity counts for the other one.
  isShared: boolean
  // The names that this entity and the other one use.
  own: string[]
  theirs: string[]
  bases: Holder[]
  theirBases: Holder[]
  isConnected: boolean
  typed: [Typed, Typed]
  error: Error | null
}

function refusedAt(typed: Typed, error: Error | null, index: number) {
  const { refusals, byField } = referenceErrors(error, index)

  return typed.current({ ...byField, ...refusalErrors(refusals) })
}

// The four sides of a many to many, as two relationships of the entity in between. In each, `name`
// is the side of that entity and `reverseName` the side of one of the two.
export function useManySides(options: Options) {
  const { pair, between, own, theirs, bases, theirBases, isConnected, typed, error } = options
  const { betweenSchema, schemas, isShared } = options
  const { entity, other, isSelf } = pair
  const taken = {
    own: [...own, ...inheritedRelationshipNames(bases)],
    reverse: isSelf ? [] : [...theirs, ...inheritedRelationshipNames(theirBases)],
    isConnected,
  }
  const suggested = manyNames(pair, taken)

  const first = newSides({
    names: {
      entity: between,
      other: entity,
      own: [],
      bases: [],
      reverse: own,
      reverseBases: bases,
    },
    // The entity in between is new, so nothing of it counts for another one.
    isShared: false,
    suggested: { name: suggested.first, reverseName: suggested.ownSide },
    schemas: sidesOf(schemas.entity, betweenSchema, schemas.entity.taken, []),
    typed: typed[0],
    api: refusedAt(typed[0], error, 0),
  })
  // To itself, both sides of the other end are names of this entity too.
  const theirTaken = [...schemas.other.taken, ...(isShared ? [first.shown.reverse] : [])]
  const reverse = isSelf ? [...own, first.values.reverseName] : theirs
  const second = newSides({
    names: {
      entity: between,
      other,
      own: [first.values.name],
      bases: [],
      reverse,
      reverseBases: isSelf ? bases : theirBases,
    },
    isShared: false,
    suggested: { name: suggested.second, reverseName: suggested.otherSide },
    schemas: sidesOf(schemas.other, betweenSchema, theirTaken, [first.shown.own]),
    typed: typed[1],
    api: refusedAt(typed[1], error, 1),
  })

  // Both are checked, so that each shows its messages, and only then is anything sent.
  function submit(otherId: string, entityId: string): NewRelationship[] | undefined {
    const [one, two] = [first.check(), second.check()]
    const isReady = one !== undefined && two !== undefined
    if (isReady) {
      typed.forEach((values) => values.markSent())

      return [
        { ...one, type: 'ManyToOne', entityId },
        { ...two, type: 'ManyToOne', entityId: otherId },
      ]
    }

    return undefined
  }

  return { first, second, submit }
}
