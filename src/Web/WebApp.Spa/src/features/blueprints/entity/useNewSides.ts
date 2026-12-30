import { generateSchemaName, isSchemaName } from '@/shared/blueprints/schemaName'

import { checkTexts, type Names, schemaErrors, type Side, type SideKey } from './relationshipDraft'
import { sideKeys, type SideValues, takenErrors } from './relationshipDraft'
import { type Connection, suggestedNames } from './relationshipNames'
import type { SchemaName } from './SideFields'
import type { Typed, TypedValues } from './useTyped'

type Options = {
  connection: Connection
  // The names that this entity and the other one use.
  own: string[]
  reverse: string[]
  isConnected: boolean
  typed: Typed
  error: Error | null
}

function valuesOf({ typed }: Typed, suggested: { name: string; reverseName: string }) {
  return { description: '', reverseDescription: '', ...suggested, ...typed } as SideValues &
    TypedValues
}

// Follows the name, until the person wants another one or none can be made from it.
function schemaNameOf(side: Side, values: SideValues & TypedValues, isRefused: boolean) {
  const keys = sideKeys[side]
  const typed = values[keys.schemaName]
  const generated = generateSchemaName(values[keys.name])
  const hasNone = values[keys.name].trim() !== '' && isSchemaName(generated ?? '') === false

  return {
    value: typed ?? generated ?? '',
    isTyped: typed !== undefined || hasNone || isRefused,
    hasNone,
  }
}

// The two sides of a relationship that is being added.
export function useNewSides({ connection, own, reverse, isConnected, typed, error }: Options) {
  const { entity, other, isSelf } = connection
  const names: Names = { entity, other, own, ...(isSelf === false && { reverse }) }
  const taken = { own, reverse: isSelf ? [] : reverse, isConnected }
  const suggested = suggestedNames(connection, taken)
  const values = valuesOf(typed, suggested)
  const api = typed.apiErrors(error, values, names)
  const schema = (side: Side) =>
    schemaNameOf(side, values, api[sideKeys[side].schemaName] !== undefined)
  const schemaNames = { own: schema('own'), reverse: schema('reverse') }

  const checked = checkTexts(values)
  const local = {
    ...checked.errors,
    ...schemaErrors({
      ...(schemaNames.own.isTyped && { schemaName: schemaNames.own.value }),
      ...(schemaNames.reverse.isTyped && { reverseSchemaName: schemaNames.reverse.value }),
    }),
  }
  const clashes = takenErrors(values, names)
  const errors = { ...(typed.isSubmitted && local), ...clashes, ...api }

  // A name takes its schema name along, until that one is typed.
  function change(key: SideKey, value: string) {
    const follows = Object.values(sideKeys).find((keys) => keys.name === key)?.schemaName
    const isFollowing = follows !== undefined && typed.typed[follows] === undefined
    typed.change({ [key]: value }, isFollowing ? [key, follows] : [key])
  }

  function isSuggested(side: Side) {
    const key = sideKeys[side].name

    return typed.typed[key] === undefined && values[key] !== ''
  }

  // A suggestion that was looked at and left is the person's choice.
  function accept(side: Side) {
    const key = sideKeys[side].name
    if (isSuggested(side)) {
      typed.change({ [key]: values[key] }, [])
    }
  }

  function schemaName(side: Side): SchemaName {
    const current = schemaNames[side]
    const onEdit = () => typed.change({ [sideKeys[side].schemaName]: current.value }, [])

    return { ...current, onEdit }
  }

  // What to send, or nothing when the form shows messages instead.
  function submit() {
    typed.submit()
    const isWrong = Object.keys({ ...local, ...clashes }).length > 0

    if (isWrong) {
      return undefined
    }

    typed.markSent()

    return {
      ...checked.value,
      schemaName: schemaNames.own.value,
      reverseSchemaName: schemaNames.reverse.value,
    }
  }

  return { values, errors, change, isSuggested, accept, schemaName, submit }
}
