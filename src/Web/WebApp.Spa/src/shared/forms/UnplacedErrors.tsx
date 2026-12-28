import type { FieldErrors } from './fieldErrors'

// An error for a field without an input still has to be read.
export function UnplacedErrors({ errors, placed }: { errors: FieldErrors; placed: string[] }) {
  const messages = Object.entries(errors)
    .filter(([field]) => !placed.includes(field))
    .flatMap(([, fieldMessages]) => fieldMessages ?? [])

  return messages.length > 0 ? (
    <p role="alert" className="text-sm text-destructive">
      {messages.join(' ')}
    </p>
  ) : null
}
