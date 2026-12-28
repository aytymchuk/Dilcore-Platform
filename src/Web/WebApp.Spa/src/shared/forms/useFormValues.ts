import { type FormEvent, useState } from 'react'

import { apiFieldErrors, type FieldErrors } from './fieldErrors'

type Check<T> = (values: T) => { value: T; errors: FieldErrors }

// Holds what was typed. Its own messages show after a submit, the API's until the field changes.
export function useFormValues<T extends object>(defaults: T, check: Check<T>, error: Error | null) {
  const [values, setValues] = useState(defaults)
  const [isSubmitted, setSubmitted] = useState(false)
  const [edited, setEdited] = useState<string[]>([])
  const checked = check(values)
  const isValid = Object.keys(checked.errors).length === 0
  const showsOwnErrors = isSubmitted && !isValid

  // Returns what to send, or nothing when the form shows messages instead.
  function submit(event: FormEvent) {
    event.preventDefault()
    setSubmitted(true)
    setEdited([])

    return isValid ? checked.value : undefined
  }

  function change(field: keyof T & string, value: string) {
    setValues((current) => ({ ...current, [field]: value }))
    setEdited((current) => [...current, field])
  }

  function reset() {
    setValues(defaults)
    setSubmitted(false)
    setEdited([])
  }

  const errors = showsOwnErrors ? checked.errors : apiFieldErrors(error, edited)

  return { values, errors, change, submit, reset }
}
