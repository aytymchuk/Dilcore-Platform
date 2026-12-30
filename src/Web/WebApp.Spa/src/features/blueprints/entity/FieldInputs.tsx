import { noSchemaNameHint, isSchemaName } from '@/shared/blueprints/schemaName'
import { Field } from '@/shared/forms/Field'
import { Button } from '@/shared/ui/button'
import { Input } from '@/shared/ui/input'
import { Textarea } from '@/shared/ui/textarea'

import { fieldTypes } from './fieldTypes'
import type { FieldForm } from './useFieldForm'

const muted = 'text-[13px] text-muted-foreground'

function TypedSchemaName({ form }: { form: FieldForm }) {
  const hasNone = isSchemaName(form.generated ?? '') === false

  return (
    <Field
      id="schemaName"
      label="Schema name"
      hint={hasNone ? noSchemaNameHint : 'It cannot be changed after the field is saved.'}
      errors={form.errors.schemaName}
    >
      {(control) => (
        <Input
          {...control}
          required
          autoComplete="off"
          spellCheck={false}
          className="max-md:h-11"
          value={form.values.schemaName}
          onChange={(event) => form.change({ schemaName: event.target.value })}
        />
      )}
    </Field>
  )
}

// Follows the name, until the person wants another one or none can be made from it.
function NewSchemaName({ form }: { form: FieldForm }) {
  if (form.isTyped) {
    return <TypedSchemaName form={form} />
  }

  if (form.generated === null) {
    return null
  }

  return (
    <p className={`${muted} -mt-2 flex items-center gap-2`}>
      <span className="min-w-0 break-all">Schema name: {form.generated}</span>
      <Button type="button" variant="link" size="xs" onClick={form.editSchemaName}>
        Edit<span className="sr-only"> schema name</span>
      </Button>
    </p>
  )
}

export function SchemaName({ form, saved }: { form: FieldForm; saved?: string }) {
  if (saved === undefined) {
    return <NewSchemaName form={form} />
  }

  return (
    <div className={`${muted} -mt-2`}>
      <p className="break-all">Schema name: {saved}</p>
      <p>The schema name stays the same once a field is saved, because stored data uses it.</p>
    </div>
  )
}

export function NameInput({ form }: { form: FieldForm }) {
  return (
    <Field id="name" label="Name" errors={form.errors.name}>
      {(control) => (
        <Input
          {...control}
          required
          autoComplete="off"
          className="max-md:h-11"
          value={form.values.name}
          onChange={(event) => form.change({ name: event.target.value })}
        />
      )}
    </Field>
  )
}

export function DescriptionInput({ form }: { form: FieldForm }) {
  return (
    <Field
      id="description"
      label="Description"
      hint="Optional. It helps people and the assistant understand this field."
      errors={form.errors.description}
    >
      {(control) => (
        <Textarea
          {...control}
          rows={2}
          value={form.values.description}
          onChange={(event) => form.change({ description: event.target.value })}
        />
      )}
    </Field>
  )
}

export function FixedType({ type }: { type: keyof typeof fieldTypes }) {
  const { label, icon: Icon } = fieldTypes[type]

  return (
    <div className="grid gap-1">
      <span className="font-medium">Type</span>
      <span className="flex items-center gap-2">
        <Icon aria-hidden="true" className="size-[18px] text-primary-text" />
        {label}
      </span>
      <span className={muted}>
        The type stays the same once a field is saved, so that your data stays correct. To use
        another type, remove this field and add a new one.
      </span>
    </div>
  )
}
