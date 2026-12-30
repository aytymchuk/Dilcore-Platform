import { generateSchemaName, isSchemaName } from '@/shared/blueprints/schemaName'
import type { FieldErrors } from '@/shared/forms/fieldErrors'

import { numbered } from './fieldNames'
import { type Holder, inheritedSchemaNames } from './inherited'
import { checkTexts, type Names, schemaErrors, type Side, type SideKey } from './relationshipDraft'
import { sideKeys, type SideValues, takenErrors } from './relationshipDraft'
import type { SchemaName } from './SchemaNameLine'
import type { Typed, TypedValues } from './useTyped'

type Options = {
  names: Names
  // What the two names hold until something is typed.
  suggested: { name: string; reverseName: string }
  typed: Typed
  // The server's messages for these values.
  api: FieldErrors
}

function valuesOf({ typed }: Typed, suggested: Options['suggested']) {
  return { description: '', reverseDescription: '', ...suggested, ...typed } as SideValues &
    TypedValues
}

// The API refuses a schema name that a base or a derived entity uses, also a generated one, so it is numbered here.
function freeSchemaName(name: string, bases: Holder[]) {
  const generated = generateSchemaName(name)
  const taken = inheritedSchemaNames(bases)
  const isTaken = generated !== null && taken.has(generated.toLowerCase())

  return isTaken ? numbered(generated, taken) : generated
}

// The bases whose schema names a side cannot use. To itself, both sides are this entity's.
function basesOf(side: Side, { bases, reverse, reverseBases = [] }: Names) {
  return side === 'reverse' && reverse ? reverseBases : bases
}

// Follows the name, until the person wants another one or none can be made from it.
function schemaNameOf(
  side: Side,
  values: SideValues & TypedValues,
  bases: Holder[],
  isRefused: boolean,
) {
  const keys = sideKeys[side]
  const typed = values[keys.schemaName]
  const generated = freeSchemaName(values[keys.name], bases)
  const hasNone = values[keys.name].trim() !== '' && isSchemaName(generated ?? '') === false

  return {
    value: typed ?? generated ?? '',
    isTyped: typed !== undefined || hasNone || isRefused,
    hasNone,
  }
}

// The two sides of one relationship that is being added.
export function newSides({ names, suggested, typed, api }: Options) {
  const values = valuesOf(typed, suggested)
  const schema = (side: Side) => {
    const isRefused = api[sideKeys[side].schemaName] !== undefined

    return schemaNameOf(side, values, basesOf(side, names), isRefused)
  }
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
  function check() {
    typed.submit()
    const isWrong = Object.keys({ ...local, ...clashes }).length > 0

    return isWrong
      ? undefined
      : {
          ...checked.value,
          schemaName: schemaNames.own.value,
          reverseSchemaName: schemaNames.reverse.value,
        }
  }

  // For a request that goes out now, so that its answer counts again for every input.
  function submit() {
    const value = check()
    if (value) {
      typed.markSent()
    }

    return value
  }

  return { values, errors, change, isSuggested, accept, schemaName, check, submit }
}

export type NewSides = ReturnType<typeof newSides>
