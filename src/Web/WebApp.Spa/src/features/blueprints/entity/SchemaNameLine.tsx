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
  // What the API adds to a typed schema name of a relationship that does not end with it.
  ending?: 'Id' | 'Ids'
}

type Props = SchemaName & { errors?: string[]; onType: (value: string) => void }

// The schema name below a name: shown as it is made, or typed.
function hintOf({ hasNone, ending }: Pick<SchemaName, 'hasNone' | 'ending'>) {
  if (hasNone) {
    return noSchemaNameHint
  }

  const added = ending ? `Ends with ${ending}, which is added if you leave it out. ` : ''

  return `${added}It cannot be changed after you save.`
}

export function SchemaNameLine(props: Props) {
  const { value, isTyped, onEdit, errors, onType } = props
  const id = useId()
  if (isTyped) {
    return (
      <Field id={id} label="Schema name" hint={hintOf(props)} errors={errors}>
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
