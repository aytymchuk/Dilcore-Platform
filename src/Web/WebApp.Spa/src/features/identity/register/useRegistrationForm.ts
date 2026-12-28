import { type FormEvent, useState } from 'react'

import { RequestError } from '@/shared/data/RequestError'
import { useRequestCommand } from '@/shared/data/useRequest'
import { useServices } from '@/shared/di/ServicesProvider'

import { registerUser } from './registerUser'
import { type FieldErrors, type Registration, validateRegistration } from './registrationSchema'

const successMessage = 'Registration successful. Welcome!'

function apiErrors(error: Error | null): FieldErrors {
  const errors = error instanceof RequestError ? error.errors : []

  return Object.assign({}, ...errors.map((e) => e.fieldErrors))
}

export function useRegistrationForm(defaults: Registration, onSettled: () => void) {
  const { notifier } = useServices()
  const command = useRequestCommand(registerUser)
  const [values, setValues] = useState(defaults)
  const [isSubmitted, setSubmitted] = useState(false)
  const checked = validateRegistration(values)
  const isValid = Object.keys(checked.errors).length === 0
  const showsOwnErrors = isSubmitted && !isValid

  function submit(event: FormEvent) {
    event.preventDefault()
    setSubmitted(true)
    if (isValid) {
      // Settled, not only succeeded: a lost answer may still have registered the user.
      command.mutate(checked.value, {
        onSuccess: () => notifier.success(successMessage),
        onSettled,
      })
    }
  }

  return {
    values,
    change: (field: keyof Registration, value: string) =>
      setValues((current) => ({ ...current, [field]: value })),
    submit,
    errors: showsOwnErrors ? checked.errors : apiErrors(command.error),
    isSending: command.isPending,
  }
}
