import { Button } from '@/shared/ui/button'

import type { Registration } from './registrationSchema'
import { RegistrationField } from './RegistrationField'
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
  // An error for a field without an input still has to be read.
  const otherErrors = Object.entries(form.errors)
    .filter(([field]) => !fieldNames.includes(field))
    .flatMap(([, messages]) => messages ?? [])

  return (
    <main className="mx-auto flex min-h-svh w-full max-w-md flex-col justify-center gap-6 px-4 py-8">
      <div className="text-center">
        <h1 className="text-2xl font-semibold">Complete your profile</h1>
        <p className="text-muted-foreground">Finalize your account setup to get started.</p>
      </div>
      <form noValidate onSubmit={form.submit} className="grid gap-4 rounded-xl border bg-card p-6">
        {fields.map(({ field, label, ...input }) => (
          <RegistrationField
            key={field}
            {...input}
            id={field}
            label={label}
            value={form.values[field]}
            errors={form.errors[field]}
            onChange={(event) => form.change(field, event.target.value)}
          />
        ))}
        {otherErrors.length > 0 && (
          <p role="alert" className="text-sm text-destructive">
            {otherErrors.join(' ')}
          </p>
        )}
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
