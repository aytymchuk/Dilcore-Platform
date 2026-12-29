import { useId } from 'react'

import { Field } from '@/shared/forms/Field'
import type { FieldErrors } from '@/shared/forms/fieldErrors'
import { UnplacedErrors } from '@/shared/forms/UnplacedErrors'
import type { WorkspaceTexts } from '@/shared/tenancy/workspaceTexts'
import { Input } from '@/shared/ui/input'
import { Textarea } from '@/shared/ui/textarea'

type Props = {
  values: WorkspaceTexts
  errors: FieldErrors
  change: (field: keyof WorkspaceTexts, value: string) => void
  systemName: string
}

// Shown, not edited: links would break if it changed.
function WebAddress({ systemName }: { systemName: string }) {
  const labelId = useId()

  return (
    <div role="group" aria-labelledby={labelId} className="grid gap-2">
      <span id={labelId} className="text-sm font-medium">
        Web address
      </span>
      <span className="break-all">
        {window.location.host}/workspaces/{systemName}
      </span>
      <p className="text-[13px] text-muted-foreground">
        This stays the same when you change the name, so links keep working.
      </p>
    </div>
  )
}

export function GeneralSettingsFields({ values, errors, change, systemName }: Props) {
  return (
    <>
      <Field
        id="name"
        label="Workspace name"
        hint="Everyone in this workspace sees this name."
        errors={errors.name}
      >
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
      <Field
        id="description"
        label="Description"
        hint="Optional. Say what this workspace is for."
        errors={errors.description}
      >
        {(control) => (
          <Textarea
            {...control}
            rows={3}
            value={values.description}
            onChange={(event) => change('description', event.target.value)}
          />
        )}
      </Field>
      <WebAddress systemName={systemName} />
      <UnplacedErrors errors={errors} placed={['name', 'description']} />
    </>
  )
}
