import type { FormEvent } from 'react'

import { useFormValues } from '@/shared/forms/useFormValues'
import { useSendCommand } from '@/shared/forms/useSendCommand'

import { createTenant } from './createTenant'
import { validateWorkspaceTexts } from '@/shared/tenancy/workspaceTexts'

const empty = { name: '', description: '' }
const successMessage = 'Workspace created'
const successDetail = ({ name }: { name: string }) => `${name} is ready.`

type Options = {
  onSuccess: (created: { systemName: string }) => void
  onSettled: () => void
}

// What the form has in common, in the popup and on the page.
export function useCreateTenantForm({ onSuccess, onSettled }: Options) {
  const command = useSendCommand(createTenant, {
    successMessage,
    successDetail,
    onSuccess,
    onSettled,
  })
  const form = useFormValues(empty, validateWorkspaceTexts, command.error)

  // Forgets what was typed, and gives up what is being sent.
  function reset() {
    command.reset()
    form.reset()
  }

  function submit(event: FormEvent) {
    const tenant = form.submit(event)
    if (tenant) {
      command.send(tenant)
    }
  }

  const { isSending, canCancel, cancel } = command

  return { ...form, submit, reset, cancel, isSending, canCancel }
}
