import { type FormEvent, useState } from 'react'

import { useRequestCommand } from '@/shared/data/useRequest'
import { useServices } from '@/shared/di/ServicesProvider'
import { useFormValues } from '@/shared/forms/useFormValues'

import { createTenant } from './createTenant'
import { validateTenant } from './tenantSchema'

const empty = { name: '', description: '' }
const successMessage = 'Workspace created.'

export function useCreateTenantForm(onSettled: () => void) {
  const { notifier } = useServices()
  const command = useRequestCommand(createTenant)
  const form = useFormValues(empty, validateTenant, command.error)
  const [isOpen, setOpen] = useState(false)

  // Closing stops waiting and forgets what was typed.
  function changeOpen(open: boolean) {
    setOpen(open)
    if (open) {
      return
    }

    command.cancel()
    form.reset()
  }

  function succeed() {
    notifier.success(successMessage)
    changeOpen(false)
  }

  function submit(event: FormEvent) {
    const tenant = form.submit(event)
    // Enter submits also while the button is disabled.
    const canSend = tenant !== undefined && !command.isPending
    if (canSend) {
      command.mutate(tenant, { onSuccess: succeed, onSettled })
    }
  }

  return { ...form, submit, isOpen, changeOpen, isSending: command.isPending }
}
