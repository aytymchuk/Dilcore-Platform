import { useId } from 'react'

import { Field } from '@/shared/forms/Field'
import { UnplacedErrors } from '@/shared/forms/UnplacedErrors'
import { Input } from '@/shared/ui/input'
import { Textarea } from '@/shared/ui/textarea'

import type { Entity } from './entity'
import { TagsField } from './TagsField'
import type { SettingsFormState } from './useSettingsForm'

type Props = { form: SettingsFormState; entity: Entity }

function BaseOnly({ form }: { form: SettingsFormState }) {
  const id = useId()

  return (
    <div className="flex gap-3">
      <input
        id={id}
        type="checkbox"
        className="mt-1 size-4 accent-primary"
        aria-describedby={`${id}-hint`}
        checked={form.values.baseOnly}
        onChange={(event) => form.change({ baseOnly: event.target.checked })}
      />
      <div>
        <label htmlFor={id} className="text-sm font-medium">
          Use only as a base for other entities
        </label>
        <p id={`${id}-hint`} className="text-[13px] text-muted-foreground">
          It will never have records of its own.
        </p>
      </div>
    </div>
  )
}

export function SettingsFields({ form, entity }: Props) {
  const { values, errors, change } = form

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
            onChange={(event) => change({ name: event.target.value })}
          />
        )}
      </Field>
      <div className="grid gap-1 text-[13px] text-muted-foreground">
        <p className="break-all">Schema name: {entity.schemaName}</p>
        {entity.basedOn?.name && <p className="break-all">Based on: {entity.basedOn.name}</p>}
      </div>
      <Field
        id="description"
        label="Description"
        hint="It helps people and the assistant find this entity."
        errors={errors.description}
      >
        {(control) => (
          <Textarea
            {...control}
            rows={3}
            value={values.description}
            onChange={(event) => change({ description: event.target.value })}
          />
        )}
      </Field>
      <TagsField form={form} />
      <BaseOnly form={form} />
      <UnplacedErrors errors={errors} placed={['name', 'description', 'tags']} />
    </>
  )
}
