import type { ReactNode } from 'react'

import { LockableForm } from '@/shared/forms/LockableForm'

import { CreateTenantFields } from './CreateTenantFields'
import type { useCreateTenantForm } from './useCreateTenantForm'

type Props = {
  form: ReturnType<typeof useCreateTenantForm>
  actions: ReactNode
  startsInName?: boolean
}

export function CreateTenantForm({ form, actions, startsInName }: Props) {
  return (
    <LockableForm
      className="grid gap-4"
      onSubmit={form.submit}
      isLocked={form.isSending}
      isSlow={form.canCancel}
      ifCancelled="the workspace may still be created"
      actions={actions}
    >
      <CreateTenantFields
        values={form.values}
        errors={form.errors}
        change={form.change}
        startsInName={startsInName}
      />
    </LockableForm>
  )
}
