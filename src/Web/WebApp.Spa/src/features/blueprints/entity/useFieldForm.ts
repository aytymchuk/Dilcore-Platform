import { type FormEvent, useState } from 'react'

import { validateEntityTexts } from '@/shared/blueprints/entityTexts'
import { schemaNameError } from '@/shared/blueprints/schemaName'
import type { FieldErrors } from '@/shared/forms/fieldErrors'

import type { DraftField } from './fieldDraft'
import type { RowErrors } from './fieldErrorPlaces'
import { generatedName, type LevelNames, needsTypedName } from './fieldNames'
import { removedNameError } from './fieldProblems'

export type FieldValues = Pick<DraftField, 'name' | 'type' | 'description' | 'schemaName'>

type Options = {
  // Left out for a field that is being added.
  field?: DraftField
  level: LevelNames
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

function schemaNameErrors(values: FieldValues, level: LevelNames): FieldErrors {
  const message = level.removed.has(values.schemaName.toLowerCase())
    ? removedNameError
    : schemaNameError(values.schemaName)

  return message ? { schemaName: [message] } : {}
}

export function useFieldForm({ field, level, errors, onDone }: Options) {
  const start = field ?? empty
  const [values, setValues] = useState<FieldValues>(start)
  const [isEditing, setEditing] = useState(false)
  const [isSubmitted, setSubmitted] = useState(false)
  const isNew = field?.saved === undefined
  const isTyped = isNew && (isEditing || values.schemaName !== '' || needsTypedName(values.name))
  const texts = validateEntityTexts(values)
  const own = { ...texts.errors, ...(isTyped && schemaNameErrors(values, level)) }
  const generated = generatedName(values.name, level).shown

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
    if (Object.keys(own).length === 0) {
      const schemaName = isTyped ? values.schemaName : ''
      onDone({ ...texts.value, type: values.type, schemaName })
    }
  }

  return {
    values,
    change,
    editSchemaName,
    submit,
    isNew,
    isTyped,
    generated,
    errors: isSubmitted && Object.keys(own).length > 0 ? own : fromApi(errors, values, start),
  }
}

export type FieldForm = ReturnType<typeof useFieldForm>
