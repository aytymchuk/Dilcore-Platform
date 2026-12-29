import { CancelButton } from '@/shared/forms/CancelButton'
import { Field } from '@/shared/forms/Field'
import { LoadingButton } from '@/shared/forms/LoadingButton'
import { LockableForm } from '@/shared/forms/LockableForm'
import { UnplacedErrors } from '@/shared/forms/UnplacedErrors'
import { Button } from '@/shared/ui/button'
import { Input } from '@/shared/ui/input'

import type { Registration } from './registrationSchema'
import { useRegistrationForm } from './useRegistrationForm'

const fields = [
  { field: 'email', label: 'Email', type: 'email', autoComplete: 'email' },
  { field: 'firstName', label: 'First name', type: 'text', autoComplete: 'given-name' },
  { field: 'lastName', label: 'Last name', type: 'text', autoComplete: 'family-name' },
] as const

const title = 'Complete your profile'
const intro =
  'We need your name and email to set up your account. Then you can create or open a workspace.'

const fieldNames: string[] = fields.map(({ field }) => field)

function RegisterActions({ form }: { form: ReturnType<typeof useRegistrationForm> }) {
  return (
    <>
      <LoadingButton
        type="submit"
        className="md:flex-1"
        isLoading={form.isSending}
        loadingLabel="Registering"
      >
        Complete registration
      </LoadingButton>
      {form.canCancel && <CancelButton onClick={form.cancel} />}
    </>
  )
}

type Props = { defaults: Registration; onSettled: () => void }

export function RegisterPage({ defaults, onSettled }: Props) {
  const form = useRegistrationForm(defaults, onSettled)
  // The BFF takes the address of the session, so it can be typed only where there is none.
  const hasSessionEmail = defaults.email.trim().length > 0
  return (
    <main className="mx-auto flex min-h-svh w-full max-w-[440px] flex-col justify-center gap-6 px-4 py-8">
      <LockableForm
        title={title}
        intro={intro}
        onSubmit={form.submit}
        isLocked={form.isSending}
        isSlow={form.canCancel}
        ifCancelled="your account may still be created"
        actions={<RegisterActions form={form} />}
      >
        {fields.map(({ field, label, ...input }) => (
          <Field key={field} id={field} label={label} errors={form.errors[field]}>
            {(control) => (
              <Input
                {...control}
                {...input}
                required
                readOnly={field === 'email' && hasSessionEmail}
                className="read-only:bg-muted read-only:text-muted-foreground"
                value={form.values[field]}
                onChange={(event) => form.change(field, event.target.value)}
              />
            )}
          </Field>
        ))}
        <UnplacedErrors errors={form.errors} placed={fieldNames} />
      </LockableForm>
      <Button asChild variant="link">
        <a href="/bff/logout">Sign out</a>
      </Button>
    </main>
  )
}
