import { useState } from 'react'

import { LockableForm } from '@/shared/forms/LockableForm'
import { Button } from '@/shared/ui/button'
import { Dialog, DialogClose, DialogContent } from '@/shared/ui/dialog'

import { ConfirmContent } from './ConfirmContent'
import type { DraftField } from './fieldDraft'
import type { RowErrors } from './fieldErrorPlaces'
import { DescriptionInput, FixedType, NameInput, SchemaName } from './FieldInputs'
import type { LevelNames } from './fieldNames'
import type { Base } from './inherited'
import { TypeCards } from './TypeCards'
import { type FieldForm, type FieldValues, useFieldForm } from './useFieldForm'

type Props = {
  entityName: string
  // Left out for a field that is being added.
  field?: DraftField
  depth: number
  level: LevelNames
  bases?: Base[]
  // Who else loses the field when it is removed.
  alsoLose: string
  errors: RowErrors
  onDone: (values: FieldValues) => void
  onRemove: () => void
  onClose: () => void
  // Gives the focus back to what opened the popup.
  onCloseAutoFocus: (event: Event) => void
}

function introOf({ entityName, field }: Props) {
  if (field?.saved) {
    return 'A clear name and description help people fill in this field correctly.'
  }

  const thing = entityName.toLowerCase()

  return `A field is one thing you want to know about each ${thing}. Choose the type carefully: it cannot be changed after you save.`
}

function Actions({ isAdding }: { isAdding: boolean }) {
  return (
    <>
      <DialogClose asChild>
        <Button type="button" variant="outline" className="max-md:h-11">
          Cancel
        </Button>
      </DialogClose>
      <Button type="submit" className="max-md:h-11">
        {isAdding ? 'Add to the list' : 'Update in the list'}
      </Button>
    </>
  )
}

type ContentProps = Props & {
  form: FieldForm
  // The person was asked about removing the field and kept it.
  isKept: boolean
  onAskRemove: () => void
}

// Errors that no input of the popup shows.
function OtherErrors({ errors }: { errors: RowErrors }) {
  return errors.other ? (
    <p role="alert" className="text-sm text-destructive">
      {errors.other.join(' ')}
    </p>
  ) : null
}

function Inputs(props: ContentProps) {
  const { form, field, depth, errors, isKept, onAskRemove } = props

  return (
    <>
      <OtherErrors errors={errors} />
      <NameInput form={form} />
      <SchemaName form={form} saved={field?.saved} />
      {field?.saved ? (
        <FixedType type={field.type} />
      ) : (
        <TypeCards
          value={form.values.type}
          depth={depth}
          onChange={(type) => form.change({ type })}
        />
      )}
      <DescriptionInput form={form} />
      {field && (
        <Button
          type="button"
          variant="link"
          className="justify-self-start px-0 text-destructive max-md:h-11"
          autoFocus={isKept}
          onClick={onAskRemove}
        >
          Remove field
        </Button>
      )}
    </>
  )
}

function removalText(name: string, entityName: string) {
  return `${name} disappears from ${entityName} and from every projection that uses it. If you add a field called ${name} again later, it starts empty.`
}

// The popup that adds a field to the list, or changes one in it. Nothing is saved from here.
export function FieldPopup(props: Props) {
  const { field, entityName, alsoLose, onClose, onRemove, onCloseAutoFocus } = props
  const [answer, setAnswer] = useState<'asked' | 'kept'>()
  const isRemoving = answer === 'asked'
  const keep = () => setAnswer('kept')
  const form = useFieldForm(props)
  // A field that was never saved goes without a question.
  const askRemove = () => (field?.saved ? setAnswer('asked') : onRemove())

  // Escape in the question goes back to the field, with what was typed.
  return (
    <Dialog open onOpenChange={isRemoving ? keep : onClose}>
      <DialogContent className="md:max-w-[620px]" onCloseAutoFocus={onCloseAutoFocus}>
        {isRemoving && field ? (
          <ConfirmContent
            title={`Remove ${field.name}?`}
            intro={`${removalText(field.name, entityName)}${alsoLose}`}
            keep="Keep field"
            confirm="Remove field"
            onKeep={keep}
            onConfirm={onRemove}
          />
        ) : (
          <LockableForm
            title={field ? 'Edit field' : 'Add field'}
            intro={introOf(props)}
            onSubmit={form.submit}
            isLocked={false}
            isSlow={false}
            actions={<Actions isAdding={field === undefined} />}
          >
            <Inputs {...props} form={form} isKept={answer === 'kept'} onAskRemove={askRemove} />
          </LockableForm>
        )}
      </DialogContent>
    </Dialog>
  )
}
