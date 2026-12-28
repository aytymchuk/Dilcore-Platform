import { Field } from '@/shared/forms/Field'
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

const fieldNames: string[] = fields.map(({ field }) => field)

type Props = { defaults: Registration; onSettled: () => void }

export function RegisterPage({ defaults, onSettled }: Props) {
  const form = useRegistrationForm(defaults, onSettled)
  return (
    <main className="mx-auto flex min-h-svh w-full max-w-md flex-col justify-center gap-6 px-4 py-8">
      <div className="text-center">
        <h1 className="text-2xl font-semibold">Complete your profile</h1>
        <p className="text-muted-foreground">Finalize your account setup to get started.</p>
      </div>
      <form noValidate onSubmit={form.submit} className="grid gap-4 rounded-xl border bg-card p-6">
        {fields.map(({ field, label, ...input }) => (
          <Field key={field} id={field} label={label} errors={form.errors[field]}>
            {(control) => (
              <Input
                {...control}
                {...input}
                required
                value={form.values[field]}
                onChange={(event) => form.change(field, event.target.value)}
              />
            )}
          </Field>
        ))}
        <UnplacedErrors errors={form.errors} placed={fieldNames} />
        <Button type="submit" disabled={form.isSending}>
          {form.isSending ? 'Registering…' : 'Complete registration'}
        </Button>
      </form>
      <Button asChild variant="link">
        <a href="/bff/logout">Sign out</a>
      </Button>
    </main>
  )
}
