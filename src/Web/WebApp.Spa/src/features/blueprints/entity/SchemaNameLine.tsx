import { useId } from 'react'

import { noSchemaNameHint } from '@/shared/blueprints/schemaName'
import { Field } from '@/shared/forms/Field'
import { Button } from '@/shared/ui/button'
import { Input } from '@/shared/ui/input'

export type SchemaName = {
  value: string
  // It can be typed, as the person chose to, or none can be made from the name.
  isTyped: boolean
  // Left out once the relationship is saved, when it cannot change.
  onEdit?: () => void
  hasNone?: boolean
}

type Props = SchemaName & { errors?: string[]; onType: (value: string) => void }

// The schema name below a name: shown as it is made, or typed.
export function SchemaNameLine({ value, isTyped, onEdit, hasNone, errors, onType }: Props) {
  const id = useId()
  if (isTyped) {
    return (
      <Field
        id={id}
        label="Schema name"
        hint={hasNone ? noSchemaNameHint : 'It cannot be changed after you save.'}
        errors={errors}
      >
        {(control) => (
          <Input
            {...control}
            required
            autoComplete="off"
            spellCheck={false}
            className="max-md:h-11"
            value={value}
            onChange={(event) => onType(event.target.value)}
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
