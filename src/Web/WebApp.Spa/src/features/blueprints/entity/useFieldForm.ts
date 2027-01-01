import { type FormEvent, useState } from 'react'

import { validateEntityTexts } from '@/shared/blueprints/entityTexts'
import { schemaNameError } from '@/shared/blueprints/schemaName'
import type { FieldErrors } from '@/shared/forms/fieldErrors'

import type { DraftField } from './fieldDraft'
import type { RowErrors } from './fieldErrorPlaces'
import { generatedName, type LevelNames, needsTypedName } from './fieldNames'
import { removedNameError } from './fieldProblems'
import { type Base, inheritedNameError } from './inherited'

export type FieldValues = Pick<DraftField, 'name' | 'type' | 'description' | 'schemaName'>

type Options = {
  // Left out for a field that is being added.
  field?: DraftField
  level: LevelNames
  // The bases, for a field of the top level. Fields inside a group have their own names.
  bases?: Base[]
  errors: RowErrors
  onDone: (values: FieldValues) => void
}

const empty: FieldValues = { name: '', type: 'String', description: '', schemaName: '' }

// The API's messages, each until its input is changed.
function fromApi(errors: RowErrors, values: FieldValues, start: FieldValues): FieldErrors {
  const inputs = ['name', 'schemaName', 'description'] as const
  const shown = inputs.filter((input) => values[input] === start[input] && errors[input])

  return Object.fromEntries(shown.map((input) => [input, errors[input]]))
}

const heldNameError = 'A relationship already has this schema name.'

function usedNameError(schemaName: string, { removed, held }: LevelNames) {
  const name = schemaName.toLowerCase()
  if (held.has(name)) {
    return heldNameError
  }

  return removed.has(name) ? removedNameError : undefined
}

function schemaNameErrors(values: FieldValues, level: LevelNames): FieldErrors {
  const message = usedNameError(values.schemaName, level) ?? schemaNameError(values.schemaName)

  return message ? { schemaName: [message] } : {}
}

// The name that a new field would get cannot be one that a base has.
function baseNameErrors(schemaName: string | null, bases: Base[]): FieldErrors {
  const message = inheritedNameError(schemaName ?? '', bases)

  return message ? { name: [message] } : {}
}

// Without a schema name input, what the API says about the schema name stands at the name.
function atName({ name, schemaName, ...errors }: FieldErrors): FieldErrors {
  const both = [...(name ?? []), ...(schemaName ?? [])]

  return both.length > 0 ? { ...errors, name: both } : errors
}

// A clash with a base stands beside what else is wrong with the name.
function withBaseErrors(shown: FieldErrors, fromBase: FieldErrors): FieldErrors {
  const names = [...new Set([...(shown.name ?? []), ...(fromBase.name ?? [])])]

  return names.length > 0 ? { ...shown, name: names } : shown
}

export function useFieldForm({ field, level, bases = [], errors, onDone }: Options) {
  const start = field ?? empty
  const [values, setValues] = useState<FieldValues>(start)
  const [isEditing, setEditing] = useState(false)
  const [isSubmitted, setSubmitted] = useState(false)
  const isNew = field?.saved === undefined
  const isTyped = isNew && (isEditing || values.schemaName !== '' || needsTypedName(values.name))
  const texts = validateEntityTexts(values)
  const own = { ...texts.errors, ...(isTyped && schemaNameErrors(values, level)) }
  const generated = generatedName(values.name, level).shown

  const isFromBase = isNew ? baseNameErrors(isTyped ? values.schemaName : generated, bases) : {}
  const isRefused = Object.keys({ ...own, ...isFromBase }).length > 0

  function change(changed: Partial<FieldValues>) {
    setValues((current) => ({ ...current, ...changed }))
  }

  function editSchemaName() {
    setEditing(true)
    change({ schemaName: generated ?? '' })
  }

  function submit(event: FormEvent) {
    event.preventDefault()
    setSubmitted(true)
    if (isRefused === false) {
      const schemaName = isTyped ? values.schemaName : ''
      onDone({ ...texts.value, type: values.type, schemaName })
    }
  }

  const refused = fromApi(errors, values, start)
  const shown =
    isSubmitted && Object.keys(own).length > 0 ? own : isTyped ? refused : atName(refused)

  return {
    values,
    change,
    editSchemaName,
    submit,
    isNew,
    isTyped,
    generated,
    errors: withBaseErrors(shown, isFromBase),
  }
}

export type FieldForm = ReturnType<typeof useFieldForm>
