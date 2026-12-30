import { useQueryClient } from '@tanstack/react-query'
import { useLayoutEffect, useRef, useState } from 'react'

import { apiFieldErrors } from '@/shared/forms/fieldErrors'
import { useSendCommand } from '@/shared/forms/useSendCommand'

import { type Entity, getEntity, isOutdated, updateEntity } from './entity'
import { diffFields } from './fieldChanges'
import { ancestorsOf, type DraftField, findField, fromSaved } from './fieldDraft'
import { placeErrors, type RowErrors } from './fieldErrorPlaces'
import { assignNames } from './fieldNames'
import { fieldsPayload } from './fieldPayload'
import { localProblems } from './fieldProblems'
import { rebaseFields } from './fieldRebase'
import { holdsFields } from './fieldTypes'

type Options = { workspace: string; latest: Entity; onChanged: () => void }

// The fields as they will be saved, and the version of the entity that they were changed over.
type Draft = { base: Entity; fields: DraftField[] }

// A draft with nothing changed follows the latest version. A changed one does too, as long as
// the saved fields are the same. Otherwise it keeps its version, so that saving is refused.
function currentDraft(held: Draft | null, latest: Entity): Draft {
  if (held === null || diffFields(fromSaved(held.base.fields), held.fields).isDirty === false) {
    return { base: latest, fields: fromSaved(latest.fields) }
  }

  const isSame = JSON.stringify(held.base.fields) === JSON.stringify(latest.fields)

  return isSame ? { ...held, base: latest } : held
}

function changeOf({ base, fields }: Draft, workspace: string) {
  const { id, eTag, name, description, tags, baseOnly } = base
  const names = assignNames(fromSaved(base.fields), fields, base.retiredFieldPaths ?? [])

  return {
    workspace,
    id,
    eTag,
    name,
    description: description ?? '',
    tags,
    baseOnly,
    fields: fieldsPayload(fields, names),
  }
}

// Which branches are open and what is searched for, kept while another section is shown.
function useTreeView() {
  const [open, setOpen] = useState<ReadonlySet<string>>(new Set())
  const [term, setTerm] = useState('')

  function toggle(key: string) {
    setOpen((current) => {
      const next = new Set(current)
      const wasOpen = next.delete(key)
      if (wasOpen) {
        return next
      }

      next.add(key)

      return next
    })
  }

  // Opens what has to be open for these fields, and what they hold, to be seen.
  function reveal(fields: DraftField[], keys: Iterable<string>) {
    const shown = [...keys].flatMap((key) => {
      const type = findField(fields, key)?.field.type

      return type && holdsFields(type)
        ? [...ancestorsOf(fields, key), key]
        : ancestorsOf(fields, key)
    })
    setOpen((current) => new Set([...current, ...shown]))
    setTerm('')
  }

  return { open, toggle, reveal, term, setTerm }
}

// The API's messages for the fields that were sent, until a field is edited.
function useRejection(error: Error | null) {
  const [sent, setSent] = useState<DraftField[]>([])
  const [edited, setEdited] = useState<ReadonlySet<string>>(new Set())
  const { byKey, general } = placeErrors(apiFieldErrors(error, []), sent)
  const shown = new Map([...byKey].filter(([key]) => edited.has(key) === false))

  function start(fields: DraftField[]) {
    setSent(fields)
    setEdited(new Set())
  }

  function edit(key: string) {
    setEdited((current) => new Set([...current, key]))
  }

  return { byKey: shown, all: byKey, sent, general, start, edit }
}

function useSave({ workspace, onChanged }: Options, onSaved: () => void) {
  const queryClient = useQueryClient()

  return useSendCommand(updateEntity, {
    successMessage: 'Changes saved',
    onSuccess: (entity) => {
      // Only this entity's: the key without the id would reach every entity of the workspace.
      const queryKey = [getEntity.name, workspace, { workspace, id: entity.id }]
      queryClient.setQueryData(queryKey, entity)
      onSaved()
      onChanged()
    },
  })
}

// What was sent since the draft's version, the newest first. A save whose answer was lost may
// have reached the server.
function useSent() {
  const [sent, setSent] = useState<DraftField[][]>([])

  return {
    sent,
    record: (fields: DraftField[]) => setSent((current) => [fields, ...current]),
    clear: () => setSent([]),
  }
}

// The draft as it is now, for what runs after a wait.
function useLatestDraft(draft: Draft) {
  const latest = useRef(draft)
  useLayoutEffect(() => {
    latest.current = draft
  })

  return latest
}

export function useFieldsDraft(options: Options) {
  const { workspace, latest } = options
  const [held, setHeld] = useState<Draft | null>(null)
  const [isAttempted, setAttempted] = useState(false)
  const [dropped, setDropped] = useState<string[]>([])
  const [seen, setSeen] = useState<Error | null>(null)
  const view = useTreeView()
  const command = useSave(options, forget)
  const rejection = useRejection(command.error)
  const saves = useSent()

  const draft = currentDraft(held, latest)
  const now = useLatestDraft(draft)
  const base = fromSaved(draft.base.fields)
  const diff = diffFields(base, draft.fields)
  const retired = draft.base.retiredFieldPaths ?? []
  const names = assignNames(base, draft.fields, retired)
  const problems = isAttempted ? localProblems(base, draft.fields) : new Map<string, RowErrors>()
  const outdated = isOutdated(command.error)

  // A refusal opens the branches of the fields that it is about.
  if (command.error !== seen) {
    setSeen(command.error)
    if (rejection.all.size > 0) {
      view.reveal(rejection.sent, rejection.all.keys())
    }
  }

  function forget() {
    setHeld(null)
    saves.clear()
    setAttempted(false)
    setDropped([])
  }

  function change(fields: DraftField[], editedKey?: string) {
    setHeld({ base: draft.base, fields })
    if (editedKey) {
      rejection.edit(editedKey)
    }
  }

  function discard() {
    forget()
    command.reset()
  }

  function save() {
    const found = localProblems(base, draft.fields)
    if (found.size > 0) {
      setAttempted(true)
      view.reveal(draft.fields, found.keys())
      return
    }

    if (diff.isDirty && outdated === false) {
      rejection.start(draft.fields)
      saves.record(draft.fields)
      setDropped([])
      command.send(changeOf(draft, workspace))
    }
  }

  // Puts what was changed over the latest version, which can then be saved.
  function moveTo(entity: Entity) {
    // It is called when the latest version has arrived, and fields may have changed meanwhile.
    const { base: before, fields } = now.current
    const rebased = rebaseFields(
      fromSaved(before.fields),
      fields,
      fromSaved(entity.fields),
      saves.sent,
    )
    saves.clear()
    setHeld({ base: entity, fields: rebased.fields })
    setDropped(rebased.dropped)
    command.reset()
  }

  const { isSending, canCancel, cancel } = command

  return {
    ...view,
    base,
    retired,
    fields: draft.fields,
    names,
    status: diff.status,
    counts: diff,
    isDirty: diff.isDirty,
    errors: new Map<string, RowErrors>([...rejection.byKey, ...problems]),
    generalErrors: rejection.general,
    dropped,
    isOutdated: outdated,
    change,
    discard,
    save,
    moveTo,
    isSending,
    canCancel,
    cancel,
  }
}

export type FieldsDraft = ReturnType<typeof useFieldsDraft>
