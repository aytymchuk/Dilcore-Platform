import { useState } from 'react'

import { takenEntityMessage, validateEntityTexts } from '@/shared/blueprints/entityTexts'
import { generateSchemaName, isSchemaName, schemaNameError } from '@/shared/blueprints/schemaName'
import type { FieldErrors } from '@/shared/forms/fieldErrors'

import { betweenName } from './relationshipNames'
import type { SchemaName } from './SchemaNameLine'

type Options = {
  entity: string
  // Nothing until the other entity is picked.
  other?: string
  isSelf: boolean
  // The names of the workspace's entities.
  taken: string[]
}

type Typed = { name?: string; schemaName?: string }

type Named = { name: string; schemaName: string }

function schemaNameOf(name: string, typed?: string) {
  const generated = generateSchemaName(name)
  const hasNone = name.trim() !== '' && isSchemaName(generated ?? '') === false

  return {
    value: typed ?? generated ?? '',
    isTyped: typed !== undefined || hasNone,
    hasNone,
  }
}

function localErrors(name: string, schemaName: ReturnType<typeof schemaNameOf>): FieldErrors {
  const { errors } = validateEntityTexts({ name, description: '' })
  const message = schemaName.isTyped ? schemaNameError(schemaName.value) : undefined

  return {
    ...(errors.name && { name: errors.name }),
    ...(message && { schemaName: [message] }),
  }
}

function suggestionFor({ entity, other, isSelf, taken }: Options) {
  return other ? betweenName({ entity, other, isSelf }, [...taken, entity]) : ''
}

// The name of the entity in between, and what was refused about it.
export function useBetween(options: Options) {
  const [typed, setTyped] = useState<Typed>({})
  const [isSubmitted, setSubmitted] = useState(false)
  const [refused, setRefused] = useState<Named>()
  // The suggestion that the person went on with. A later reading of the entities, after an attempt
  // whose outcome is unknown, must not number it anew: a second try would make a second entity.
  const [kept, setKept] = useState<string>()

  const name = typed.name ?? kept ?? suggestionFor(options)
  const schema = schemaNameOf(name, typed.schemaName)
  const local = localErrors(name, schema)
  const isRefused = refused?.name === name && refused.schemaName === schema.value
  const errors: FieldErrors = {
    ...(isSubmitted && local),
    ...(isRefused && { name: [takenEntityMessage(name, schema.value, schema.isTyped)] }),
  }
  const change = (values: Typed) => setTyped((current) => ({ ...current, ...values }))
  const schemaName: SchemaName = {
    ...schema,
    onEdit: () => change({ schemaName: schema.value }),
  }

  // A refused suggestion stays as it is, and is one no longer.
  function refuse() {
    change({ name })
    setRefused({ name, schemaName: schema.value })
  }

  // What to send, or nothing when the form shows messages instead.
  function submit(): Named | undefined {
    setSubmitted(true)
    const isWrong = isRefused || Object.keys(local).length > 0
    if (isWrong) {
      return undefined
    }

    setKept(name)

    return { name: name.trim(), schemaName: schema.value }
  }

  function reset() {
    setTyped({})
    setSubmitted(false)
    setRefused(undefined)
    setKept(undefined)
  }

  const isSuggested = typed.name === undefined && name !== ''

  return { name, schemaName, errors, isSuggested, change, refuse, submit, reset }
}

export type Between = ReturnType<typeof useBetween>
