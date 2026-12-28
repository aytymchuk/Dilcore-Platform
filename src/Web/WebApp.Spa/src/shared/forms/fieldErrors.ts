import { z } from 'zod'

import { RequestError } from '@/shared/data/RequestError'

export type FieldErrors = Partial<Record<string, string[]>>

// The value is what to send; the errors are empty when it may be sent.
export function validate<T>(schema: z.ZodType<T>, input: T) {
  const parsed = schema.safeParse(input)
  const errors: FieldErrors = parsed.success ? {} : z.flattenError(parsed.error).fieldErrors

  return { value: parsed.data ?? input, errors }
}

// The API's message for a field is out of date once the field is edited.
export function apiFieldErrors(error: Error | null, edited: string[]): FieldErrors {
  const errors = error instanceof RequestError ? error.errors : []
  const fieldErrors: FieldErrors = Object.assign({}, ...errors.map((e) => e.fieldErrors))

  return Object.fromEntries(
    Object.entries(fieldErrors).filter(([field]) => !edited.includes(field)),
  )
}
