import { useQueryClient } from '@tanstack/react-query'
import { type FormEvent, useState } from 'react'

import { apiFieldErrors } from '@/shared/forms/fieldErrors'
import { useSendCommand } from '@/shared/forms/useSendCommand'

import { changeOf, checkValues, currentDraft, differs, type Draft, rebase, valuesOf } from './draft'
import type { Values } from './draft'
import { type Entity, getEntity, isOutdated, updateEntity } from './entity'

type Options = { workspace: string; latest: Entity; onChanged: () => void }

export function useSettingsForm({ workspace, latest, onChanged }: Options) {
  const queryClient = useQueryClient()
  const [held, setHeld] = useState<Draft | null>(null)
  const [edited, setEdited] = useState<string[]>([])
  const command = useSendCommand(updateEntity, {
    successMessage: 'Changes saved',
    onSuccess: saved,
  })

  const draft = currentDraft(held, latest)
  const base = valuesOf(draft.base)
  const own = checkValues(draft.values)
  const errors = { ...own, ...apiFieldErrors(command.error, edited) }
  const isDirty = differs(draft.values, base)
  const outdated = isOutdated(command.error)
  const isValid = Object.keys(own).length === 0
  const canSave = isDirty && isValid && outdated === false

  function saved(entity: Entity) {
    // Only this entity's: the key without the id would reach every entity of the workspace.
    const queryKey = [getEntity.name, workspace, { workspace, id: entity.id }]
    queryClient.setQueryData(queryKey, entity)
    setHeld(null)
    onChanged()
  }

  function change(changed: Partial<Values>) {
    setHeld({ base: draft.base, values: { ...draft.values, ...changed } })
    setEdited((current) => [...current, ...Object.keys(changed)])
  }

  function submit(event: FormEvent) {
    event.preventDefault()
    if (canSave) {
      setEdited([])
      const { id, eTag } = draft.base
      command.send({ ...changeOf(draft.values), workspace, id, eTag })
    }
  }

  // Puts what was typed over the latest version, which can then be saved.
  function moveTo(entity: Entity) {
    setHeld(rebase(draft, entity))
    command.reset()
  }

  const { isSending, canCancel, cancel } = command

  return {
    values: draft.values,
    errors,
    isDirty,
    isOutdated: outdated,
    canSave,
    change,
    submit,
    moveTo,
    isSending,
    canCancel,
    cancel,
  }
}

export type SettingsFormState = ReturnType<typeof useSettingsForm>
