import type { FieldErrors } from '@/shared/forms/fieldErrors'

import { checkTexts, type Names, schemaErrors, type Side, type SideKey } from './relationshipDraft'
import { sideKeys, type SideValues, takenErrors } from './relationshipDraft'
import type { SchemaName } from './SchemaNameLine'
import { finalSchemaName, type SideSchema, suggestedSchemaName } from './sideSchemaName'
import type { Typed, TypedValues } from './useTyped'

type Options = {
  names: Names
  // What the two names hold until something is typed.
  suggested: { name: string; reverseName: string }
  // What the API makes the two schema names from.
  schemas: Record<Side, SideSchema>
  // To itself, or to a base or a derived entity: the first side counts for the second one.
  isShared: boolean
  typed: Typed
  // The server's messages for these values.
  api: FieldErrors
}

function valuesOf({ typed }: Typed, suggested: Options['suggested']) {
  return { description: '', reverseDescription: '', ...suggested, ...typed } as SideValues &
    TypedValues
}

// Shows what the API will make, until the person wants another one or the typed one was refused.
function schemaNameOf(schema: SideSchema, typed: string | undefined, isRefused: boolean) {
  return {
    value: typed ?? suggestedSchemaName(schema),
    isTyped: typed !== undefined || isRefused,
    ending: schema.isMany ? ('Ids' as const) : ('Id' as const),
  }
}

// When the first side counts on the entity of the second one too, the second cannot have its name.
function schemaNamesOf({ schemas, isShared, api }: Options, values: SideValues & TypedValues) {
  const isRefused = (side: Side) => api[sideKeys[side].schemaName] !== undefined
  const own = schemaNameOf(schemas.own, values.schemaName, isRefused('own'))
  const first = finalSchemaName(own.value, schemas.own.isMany).toLowerCase()
  const taken = [...schemas.reverse.taken, ...(isShared ? [first] : [])]
  const schema = { ...schemas.reverse, taken }
  const reverse = schemaNameOf(schema, values.reverseSchemaName, isRefused('reverse'))

  return { own, reverse }
}

// The two sides of one relationship that is being added.
export function newSides(options: Options) {
  const { names, suggested, typed, api } = options
  const values = valuesOf(typed, suggested)
  const schemaNames = schemaNamesOf(options, values)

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

  function change(key: SideKey, value: string) {
    typed.change({ [key]: value })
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
          // Left empty, the API makes them.
          schemaName: values.schemaName ?? '',
          reverseSchemaName: values.reverseSchemaName ?? '',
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

  const shown = {
    own: finalSchemaName(schemaNames.own.value, options.schemas.own.isMany).toLowerCase(),
    reverse: finalSchemaName(
      schemaNames.reverse.value,
      options.schemas.reverse.isMany,
    ).toLowerCase(),
  }

  return { values, errors, change, isSuggested, accept, schemaName, shown, check, submit }
}

export type NewSides = ReturnType<typeof newSides>
