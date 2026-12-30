import { useId } from 'react'

import { noSchemaNameHint } from '@/shared/blueprints/schemaName'
import { Field } from '@/shared/forms/Field'
import type { FieldErrors } from '@/shared/forms/fieldErrors'
import { Button } from '@/shared/ui/button'
import { Input } from '@/shared/ui/input'

import { type Side, type SideKey, sideKeys, type SideValues } from './relationshipDraft'

export type SchemaName = {
  value: string
  // It can be typed, as the person chose to, or none can be made from the name.
  isTyped: boolean
  // Left out once the relationship is saved, when it cannot change.
  onEdit?: () => void
  hasNone?: boolean
}

type Props = {
  title: string
  side: Side
  values: SideValues
  errors: FieldErrors
  schemaName: SchemaName
  onChange: (key: SideKey, value: string) => void
  // The name shown is a suggestion, until it is changed or left.
  isSuggested?: boolean
  onLeaveName?: () => void
}

function NameInput({ side, values, errors, isSuggested, onChange, onLeaveName }: Props) {
  const key = sideKeys[side].name
  const id = useId()

  return (
    <Field id={id} label="Name" mark={isSuggested ? 'Suggested' : undefined} errors={errors[key]}>
      {(control) => (
        <Input
          {...control}
          required
          autoComplete="off"
          className="max-md:h-11"
          value={values[key]}
          onChange={(event) => onChange(key, event.target.value)}
          onBlur={onLeaveName}
        />
      )}
    </Field>
  )
}

function SchemaNameLine({ side, errors, schemaName, onChange }: Props) {
  const key = sideKeys[side].schemaName
  const id = useId()
  const { value, isTyped, onEdit, hasNone } = schemaName
  if (isTyped) {
    return (
      <Field
        id={id}
        label="Schema name"
        hint={hasNone ? noSchemaNameHint : 'It cannot be changed after you save.'}
        errors={errors[key]}
      >
        {(control) => (
          <Input
            {...control}
            required
            autoComplete="off"
            spellCheck={false}
            className="max-md:h-11"
            value={value}
            onChange={(event) => onChange(key, event.target.value)}
          />
        )}
      </Field>
    )
  }

  if (value === '') {
    return null
  }

  return (
    <p className="-mt-2 flex items-center gap-2 text-[13px] text-muted-foreground">
      <span className="min-w-0 break-all">Schema name: {value}</span>
      {onEdit && (
        <Button type="button" variant="link" size="xs" className="max-md:h-11" onClick={onEdit}>
          Edit<span className="sr-only"> schema name</span>
        </Button>
      )}
    </p>
  )
}

function DescriptionInput({ side, values, errors, onChange }: Props) {
  const key = sideKeys[side].description
  const id = useId()

  return (
    <Field id={id} label="Description" errors={errors[key]}>
      {(control) => (
        <Input
          {...control}
          autoComplete="off"
          placeholder="Optional"
          className="max-md:h-11"
          value={values[key]}
          onChange={(event) => onChange(key, event.target.value)}
        />
      )}
    </Field>
  )
}

// What one of the two entities calls the relationship.
export function SideFields(props: Props) {
  const titleId = useId()

  return (
    <div role="group" aria-labelledby={titleId} className="grid gap-4">
      <h3 id={titleId} className="text-sm font-semibold break-words">
        {props.title}
      </h3>
      <NameInput {...props} />
      <SchemaNameLine {...props} />
      <DescriptionInput {...props} />
    </div>
  )
}
