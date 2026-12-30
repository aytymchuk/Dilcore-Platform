import { newSides } from './newSides'
import { referenceErrors } from './referenceErrors'
import { type Names, refusalErrors, type SideValues } from './relationshipDraft'
import { manyNames, type Pair } from './relationshipNames'
import type { NewRelationship } from './relationships'
import type { Typed } from './useTyped'

type Options = {
  pair: Pair
  // The name of the entity in between.
  between: string
  // The names that this entity and the other one use.
  own: string[]
  theirs: string[]
  isConnected: boolean
  typed: [Typed, Typed]
  error: Error | null
}

function refusedAt(typed: Typed, error: Error | null, index: number) {
  return (values: SideValues, names: Names) => {
    const { refusals, byField } = referenceErrors(error, index)

    return typed.current({ ...byField, ...refusalErrors(refusals, values, names) })
  }
}

// The four sides of a many to many, as two relationships of the entity in between. In each, `name`
// is the side of that entity and `reverseName` the side of one of the two.
export function useManySides(options: Options) {
  const { pair, between, own, theirs, isConnected, typed, error } = options
  const { entity, other, isSelf } = pair
  const taken = { own, reverse: isSelf ? [] : theirs, isConnected }
  const suggested = manyNames(pair, taken)

  const first = newSides({
    names: { entity: between, other: entity, own: [], reverse: own },
    suggested: { name: suggested.first, reverseName: suggested.ownSide },
    typed: typed[0],
    refused: refusedAt(typed[0], error, 0),
  })
  // To itself, both sides of the other end are names of this entity too.
  const reverse = isSelf ? [...own, first.values.reverseName] : theirs
  const second = newSides({
    names: { entity: between, other, own: [first.values.name], reverse },
    suggested: { name: suggested.second, reverseName: suggested.otherSide },
    typed: typed[1],
    refused: refusedAt(typed[1], error, 1),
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
