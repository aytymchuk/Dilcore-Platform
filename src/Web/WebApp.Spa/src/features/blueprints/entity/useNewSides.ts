import { newSides } from './newSides'
import type { Names } from './relationshipDraft'
import { type Connection, suggestedNames } from './relationshipNames'
import type { Typed } from './useTyped'

type Options = {
  connection: Connection
  // The names that this entity and the other one use.
  own: string[]
  reverse: string[]
  isConnected: boolean
  typed: Typed
  error: Error | null
}

// The two sides of a relationship between two entities.
export function useNewSides({ connection, own, reverse, isConnected, typed, error }: Options) {
  const { entity, other, isSelf } = connection
  const names: Names = { entity, other, own, ...(isSelf === false && { reverse }) }
  const taken = { own, reverse: isSelf ? [] : reverse, isConnected }

  return newSides({
    names,
    suggested: suggestedNames(connection, taken),
    typed,
    refused: (values, about) => typed.apiErrors(error, values, about),
  })
}
