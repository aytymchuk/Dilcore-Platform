import { z } from 'zod'

// The limits and rules of RegisterUserDtoValidator in Identity.Contracts.
const maxEmailLength = 100
const maxNameLength = 50
const emailPattern = /^[^@]+@[^@]+$/
const namePattern = /^[\p{L}\p{M}\s'-]*$/u

function text(label: string, maxLength: number) {
  return z
    .string()
    .trim()
    .min(1, { error: `${label} is required.`, abort: true })
    .max(maxLength, `${label} cannot be longer than ${maxLength} characters.`)
}

function name(label: string) {
  return text(label, maxNameLength).regex(
    namePattern,
    `${label} can have only letters, spaces, hyphens and apostrophes.`,
  )
}

const registrationSchema = z.object({
  email: text('Email', maxEmailLength).regex(emailPattern, 'Enter a valid email address.'),
  firstName: name('First name'),
  lastName: name('Last name'),
})

export type Registration = z.infer<typeof registrationSchema>

export type FieldErrors = Partial<Record<string, string[]>>

// The value is what to send; the errors are empty when it may be sent.
export function validateRegistration(input: Registration) {
  const parsed = registrationSchema.safeParse(input)
  const errors: FieldErrors = parsed.success ? {} : z.flattenError(parsed.error).fieldErrors

  return { value: parsed.data ?? input, errors }
}
