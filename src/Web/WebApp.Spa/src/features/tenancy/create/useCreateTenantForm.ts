import { type FormEvent, useState } from 'react'

import { useFormValues } from '@/shared/forms/useFormValues'
import { useSendCommand } from '@/shared/forms/useSendCommand'

import { createTenant } from './createTenant'
import { validateTenant } from './tenantSchema'

const empty = { name: '', description: '' }
const successMessage = 'Workspace created'
const successDetail = ({ name }: { name: string }) => `${name} is ready.`

export function useCreateTenantForm(onSettled: () => void) {
  const [isOpen, setOpen] = useState(false)
  const command = useSendCommand(createTenant, {
    successMessage,
    successDetail,
    onSuccess: close,
    onSettled,
  })
  const form = useFormValues(empty, validateTenant, command.error)

  // Closing forgets what was typed.
  function close() {
    setOpen(false)
    command.reset()
    form.reset()
  }

  // While sending, the dialog can be closed only by giving up the wait.
  function changeOpen(open: boolean) {
    if (open) {
      setOpen(true)
      return
    }

    if (command.isSending) {
      command.cancel()
    }

    close()
  }

  function submit(event: FormEvent) {
    const tenant = form.submit(event)
    if (tenant) {
      command.send(tenant)
    }
  }

  const { isSending, canCancel } = command

  return { ...form, submit, isOpen, changeOpen, isSending, canCancel }
}
