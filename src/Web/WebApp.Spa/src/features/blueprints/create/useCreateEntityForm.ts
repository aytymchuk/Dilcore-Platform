import { type FormEvent, useState } from 'react'

import { isTakenEntityError, takenEntityMessage } from '@/shared/blueprints/entityTexts'
import { generateSchemaName } from '@/shared/blueprints/schemaName'
import { RequestError } from '@/shared/data/RequestError'
import { useFormValues } from '@/shared/forms/useFormValues'
import { useSendCommand } from '@/shared/forms/useSendCommand'

import { createEntity, type NewEntity } from './createEntity'
import { checkDraft, type Draft, emptyDraft, needsSchemaName } from './draft'

type Options = { workspace: string; onSuccess: (id: string) => void }

function toEntity(draft: Draft, isTyped: boolean): NewEntity {
  const { name, schemaName, description, basedOn, baseOnly } = draft

  return {
    name,
    description,
    baseOnly: baseOnly === 'yes',
    ...(isTyped && { schemaName }),
    ...(basedOn && { basedOn }),
  }
}

function isTaken(error: Error | null) {
  return error instanceof RequestError && error.errors.some(isTakenEntityError)
}

export function useCreateEntityForm({ workspace, onSuccess }: Options) {
  const [isEditing, setEditing] = useState(false)
  // What was refused as taken, until the name or the schema name changes.
  const [refused, setRefused] = useState<Draft>()
  const command = useSendCommand(createEntity, {
    successMessage: 'Entity created',
    successDetail: (entity) => entity.name,
    onSuccess: (created) => onSuccess(created.id),
  })
  const form = useFormValues(emptyDraft, (draft) => checkDraft(draft, isEditing), command.error)
  const isTyped = needsSchemaName(form.values, isEditing)
  const isStillRefused =
    isTaken(command.error) &&
    refused?.name === form.values.name &&
    refused.schemaName === form.values.schemaName

  function submit(event: FormEvent) {
    const draft = form.submit(event)
    if (draft) {
      setRefused(form.values)
      command.send({ ...toEntity(draft, isTyped), workspace })
    }
  }

  function editSchemaName() {
    setEditing(true)
    form.change('schemaName', generateSchemaName(form.values.name) ?? '')
  }

  function reset() {
    setEditing(false)
    setRefused(undefined)
    form.reset()
    command.reset()
  }

  const { isSending, canCancel, cancel } = command

  return {
    values: form.values,
    errors: form.errors,
    change: form.change,
    generated: generateSchemaName(form.values.name),
    isTyped,
    taken: isStillRefused
      ? takenEntityMessage(form.values.name, form.values.schemaName, isTyped)
      : undefined,
    editSchemaName,
    submit,
    reset,
    isSending,
    canCancel,
    cancel,
  }
}

export type CreateEntityFormState = ReturnType<typeof useCreateEntityForm>
