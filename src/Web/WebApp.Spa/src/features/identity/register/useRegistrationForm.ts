import type { FormEvent } from 'react'

import { useFormValues } from '@/shared/forms/useFormValues'
import { useSendCommand } from '@/shared/forms/useSendCommand'

import { registerUser } from './registerUser'
import { type Registration, validateRegistration } from './registrationSchema'

const successMessage = 'Registration successful'
const successDetail = () => 'Welcome!'

export function useRegistrationForm(defaults: Registration, onSettled: () => void) {
  // Settled, not only succeeded: a lost answer may still have registered the user.
  const command = useSendCommand(registerUser, { successMessage, successDetail, onSettled })
  const form = useFormValues(defaults, validateRegistration, command.error)

  function submit(event: FormEvent) {
    const registration = form.submit(event)
    if (registration) {
      command.send(registration)
    }
  }

  const { isSending, canCancel, cancel } = command

  return { ...form, submit, isSending, canCancel, cancel }
}
