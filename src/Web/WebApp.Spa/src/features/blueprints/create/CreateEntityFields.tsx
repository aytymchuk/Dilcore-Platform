import { Field } from '@/shared/forms/Field'
import { UnplacedErrors } from '@/shared/forms/UnplacedErrors'
import { Input } from '@/shared/ui/input'
import { Textarea } from '@/shared/ui/textarea'

import { MoreOptions } from './MoreOptions'
import { SchemaNameField } from './SchemaNameField'
import type { CreateEntityFormState } from './useCreateEntityForm'

const placed = ['name', 'schemaName', 'description', 'basedOn']

type Props = { workspace: string; form: CreateEntityFormState }

export function CreateEntityFields({ workspace, form }: Props) {
  const { values, errors, change, taken } = form

  return (
    <>
      <Field id="name" label="Name" errors={errors.name}>
        {(control) => (
          <Input
            {...control}
            required
            autoComplete="off"
            className="max-md:h-11"
            value={values.name}
            onChange={(event) => change('name', event.target.value)}
          />
        )}
      </Field>
      {taken && (
        <p role="alert" className="-mt-2 text-sm text-destructive">
          {taken}
        </p>
      )}
      <SchemaNameField form={form} />
      <Field
        id="description"
        label="Description"
        hint="Optional. It helps people and the assistant find this entity."
        errors={errors.description}
      >
        {(control) => (
          <Textarea
            {...control}
            rows={2}
            value={values.description}
            onChange={(event) => change('description', event.target.value)}
          />
        )}
      </Field>
      <MoreOptions workspace={workspace} form={form} />
      <UnplacedErrors errors={errors} placed={placed} />
    </>
  )
}
