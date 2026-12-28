import type { FormEvent } from 'react'

import { useRequestCommand } from '@/shared/data/useRequest'
import { useServices } from '@/shared/di/ServicesProvider'
import { useFormValues } from '@/shared/forms/useFormValues'

import { registerUser } from './registerUser'
import { type Registration, validateRegistration } from './registrationSchema'

const successMessage = 'Registration successful. Welcome!'

export function useRegistrationForm(defaults: Registration, onSettled: () => void) {
  const { notifier } = useServices()
  const command = useRequestCommand(registerUser)
  const form = useFormValues(defaults, validateRegistration, command.error)

  function submit(event: FormEvent) {
    const registration = form.submit(event)
    if (registration) {
      // Settled, not only succeeded: a lost answer may still have registered the user.
      command.mutate(registration, {
        onSuccess: () => notifier.success(successMessage),
        onSettled,
      })
    }
  }

  return { ...form, submit, isSending: command.isPending }
}
