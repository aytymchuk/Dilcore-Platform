import type { FieldErrors } from '@/shared/forms/fieldErrors'
import { Field } from '@/shared/forms/Field'
import { UnplacedErrors } from '@/shared/forms/UnplacedErrors'
import { useStartFocus } from '@/shared/loading/useStartFocus'
import { Input } from '@/shared/ui/input'
import { Textarea } from '@/shared/ui/textarea'

import type { WorkspaceTexts } from '@/shared/tenancy/workspaceTexts'

type Props = {
  startsInName?: boolean
  values: WorkspaceTexts
  errors: FieldErrors
  change: (field: keyof WorkspaceTexts, value: string) => void
}

export function CreateTenantFields({ values, errors, change, startsInName }: Props) {
  const nameRef = useStartFocus<HTMLInputElement>(startsInName)

  return (
    <>
      <Field id="name" label="Name" errors={errors.name}>
        {(control) => (
          <Input
            {...control}
            required
            ref={nameRef}
            autoComplete="off"
            placeholder="Olive & Oak"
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
      <UnplacedErrors errors={errors} placed={['name', 'description']} />
    </>
  )
}
