import { Dialog, DialogContent } from '@/shared/ui/dialog'

import { ConfirmContent } from './ConfirmContent'
import type { Entity } from './entity'
import { addField, findField, newKey, removeField, updateField } from './fieldDraft'
import { FieldDetails } from './FieldDetails'
import { levelNames } from './fieldNames'
import { FieldPopup } from './FieldPopup'
import { alsoLose } from './inherited'
import type { FieldValues } from './useFieldForm'
import type { FieldsDraft } from './useFieldsDraft'

export type Popup =
  { kind: 'add'; parentKey: string | null } | { kind: 'edit'; key: string } | { kind: 'discard' }

type Props = {
  popup: Popup
  entity: Entity
  draft: FieldsDraft
  isViewOnly: boolean
  onClose: () => void
  onCloseAutoFocus: (event: Event) => void
}

function DiscardPopup({ draft, onClose, onCloseAutoFocus }: Props) {
  return (
    <Dialog open onOpenChange={onClose}>
      <DialogContent onCloseAutoFocus={onCloseAutoFocus}>
        <ConfirmContent
          title="Discard changes?"
          intro="Your changes to the fields will be lost."
          keep="Keep editing"
          confirm="Discard changes"
          onKeep={onClose}
          onConfirm={() => {
            draft.discard()
            onClose()
          }}
        />
      </DialogContent>
    </Dialog>
  )
}

function AddPopup(props: Props & { parentKey: string | null }) {
  const { parentKey, entity, draft, onClose } = props
  const parent = parentKey === null ? undefined : findField(draft.fields, parentKey)

  function add(values: FieldValues) {
    const key = newKey()
    const field = { ...values, key, fields: [] }
    draft.change(addField(draft.fields, parentKey, field), parentKey ?? undefined)
    // A new group is open, so that the way to add to it shows.
    draft.reveal(addField(draft.fields, parentKey, field), [key])
    onClose()
  }

  return (
    <FieldPopup
      {...props}
      entityName={entity.name}
      alsoLose=""
      bases={parentKey === null ? entity.bases : undefined}
      depth={(parent?.depth ?? 0) + 1}
      level={levelNames(
        draft.base,
        draft.fields,
        parentKey,
        undefined,
        draft.retired,
        draft.heldNames,
      )}
      errors={{}}
      onDone={add}
      onRemove={onClose}
    />
  )
}

function EditPopup(props: Props & { fieldKey: string }) {
  const { fieldKey, entity, draft, onClose, isViewOnly } = props
  const found = findField(draft.fields, fieldKey)
  if (found === undefined) {
    return null
  }

  const { field, parent, depth } = found
  if (isViewOnly) {
    const schemaName = draft.names.get(field.key)?.shown ?? ''

    return <FieldDetails {...props} field={field} schemaName={schemaName} />
  }

  return (
    <FieldPopup
      {...props}
      entityName={entity.name}
      alsoLose={alsoLose(entity)}
      bases={parent ? undefined : entity.bases}
      field={field}
      depth={depth}
      level={levelNames(
        draft.base,
        draft.fields,
        parent?.key ?? null,
        fieldKey,
        draft.retired,
        draft.heldNames,
      )}
      errors={draft.errors.get(fieldKey) ?? {}}
      onDone={(values) => {
        draft.change(updateField(draft.fields, fieldKey, values), fieldKey)
        onClose()
      }}
      onRemove={() => {
        draft.change(removeField(draft.fields, fieldKey), parent?.key)
        onClose()
      }}
    />
  )
}

export function FieldPopups(props: Props) {
  const { popup, isViewOnly } = props
  if (popup.kind === 'add') {
    // Nothing can be added by a person who may only look.
    return isViewOnly ? null : <AddPopup {...props} parentKey={popup.parentKey} />
  }

  if (popup.kind === 'edit') {
    return <EditPopup key={popup.key} {...props} fieldKey={popup.key} />
  }

  return <DiscardPopup {...props} />
}
