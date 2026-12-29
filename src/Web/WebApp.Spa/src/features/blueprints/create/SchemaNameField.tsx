import { Field } from '@/shared/forms/Field'
import { Button } from '@/shared/ui/button'
import { Input } from '@/shared/ui/input'

import { isSchemaName } from './schemaName'
import type { CreateEntityFormState } from './useCreateEntityForm'

const muted = 'text-[13px] text-muted-foreground'

function hint({ generated, values }: CreateEntityFormState) {
  const hasNone = values.name.trim() !== '' && isSchemaName(generated ?? '') === false

  return hasNone
    ? 'We cannot make one from this name. Type one, in English letters and digits.'
    : 'It cannot be changed after the entity is created.'
}

// Follows the name, until the person wants another one or none can be made from it.
export function SchemaNameField({ form }: { form: CreateEntityFormState }) {
  const { isTyped, generated, values, errors, change, editSchemaName } = form

  if (isTyped) {
    return (
      <Field id="schemaName" label="Schema name" hint={hint(form)} errors={errors.schemaName}>
        {(control) => (
          <Input
            {...control}
            required
            autoComplete="off"
            spellCheck={false}
            className="max-md:h-11"
            value={values.schemaName}
            onChange={(event) => change('schemaName', event.target.value)}
          />
        )}
      </Field>
    )
  }

  if (generated === null) {
    return null
  }

  return (
    <p className={`${muted} -mt-2 flex items-center gap-2`}>
      <span className="min-w-0 break-all">Schema name: {generated}</span>
      <Button type="button" variant="link" size="xs" onClick={editSchemaName}>
        Edit<span className="sr-only"> schema name</span>
      </Button>
    </p>
  )
}
