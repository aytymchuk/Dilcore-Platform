import { useQueryClient } from '@tanstack/react-query'
import { type FormEvent, useState } from 'react'

import { apiFieldErrors, type FieldErrors } from '@/shared/forms/fieldErrors'
import { useSendCommand } from '@/shared/forms/useSendCommand'
import { validateWorkspaceTexts, type WorkspaceTexts } from '@/shared/tenancy/workspaceTexts'

import { currentDraft, differs, type Draft, fields, rebase, textsOf } from './draft'
import {
  getWorkspaceSettings,
  isOutdated,
  updateWorkspace,
  type WorkspaceSettings,
} from './workspaceSettings'

// A field that was not changed gets no message, whatever the server holds.
function ownErrors(all: FieldErrors, typed: WorkspaceTexts, base: WorkspaceTexts) {
  const changed = fields.filter((field) => typed[field] !== base[field] && all[field])

  return Object.fromEntries(changed.map((field) => [field, all[field]]))
}

export function useGeneralSettingsForm(latest: WorkspaceSettings, onSaved: () => void) {
  const queryClient = useQueryClient()
  const [held, setHeld] = useState<Draft | null>(null)
  const [edited, setEdited] = useState<string[]>([])
  const command = useSendCommand(updateWorkspace, {
    successMessage: 'Changes saved',
    onSuccess: saved,
  })

  const draft = currentDraft(held, latest)
  const base = textsOf(draft.base)
  const checked = validateWorkspaceTexts(draft.values)
  const errors: FieldErrors = {
    ...ownErrors(checked.errors, draft.values, base),
    ...apiFieldErrors(command.error, edited),
  }
  const isDirty = differs(draft.values, base)
  const outdated = isOutdated(command.error)
  // Spaces at either end are not sent, so they are no change.
  const isChanged = differs(checked.value, validateWorkspaceTexts(base).value)
  const isValid = Object.keys(checked.errors).length === 0
  const canSave = isChanged && isValid && outdated === false

  function saved(settings: WorkspaceSettings) {
    queryClient.setQueriesData({ queryKey: [getWorkspaceSettings.name] }, settings)
    setHeld(null)
    onSaved()
  }

  function change(field: keyof WorkspaceTexts, value: string) {
    setHeld({ base: draft.base, values: { ...draft.values, [field]: value } })
    setEdited((current) => [...current, field])
  }

  function submit(event: FormEvent) {
    event.preventDefault()
    if (canSave) {
      setEdited([])
      const { systemName: workspace, eTag } = draft.base
      command.send({ ...checked.value, eTag, workspace })
    }
  }

  // Puts what was typed over the latest version, which can then be saved.
  function moveTo(settings: WorkspaceSettings) {
    setHeld(rebase(draft, settings))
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
