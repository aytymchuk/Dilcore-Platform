import { useId } from 'react'

import { Field } from '@/shared/forms/Field'
import type { FieldErrors } from '@/shared/forms/fieldErrors'
import { Input } from '@/shared/ui/input'

import { type Side, type SideKey, sideKeys, type SideValues } from './relationshipDraft'
import { type SchemaName, SchemaNameLine } from './SchemaNameLine'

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

function SideSchemaName({ side, errors, schemaName, onChange }: Props) {
  const key = sideKeys[side].schemaName

  return (
    <SchemaNameLine {...schemaName} errors={errors[key]} onType={(value) => onChange(key, value)} />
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
      <SideSchemaName {...props} />
      <DescriptionInput {...props} />
    </div>
  )
}
