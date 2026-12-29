import type { ReactNode } from 'react'

import { LockableForm } from '@/shared/forms/LockableForm'

import { CreateTenantFields } from './CreateTenantFields'
import type { useCreateTenantForm } from './useCreateTenantForm'

// Says what a workspace is, in the popup and on the page.
const intro =
  'A workspace keeps your data, pages and team in one place. Name it after your company or project.'

type Props = {
  title: string
  form: ReturnType<typeof useCreateTenantForm>
  actions: ReactNode
  startsInName?: boolean
}

export function CreateTenantForm({ title, form, actions, startsInName }: Props) {
  return (
    <LockableForm
      title={title}
      intro={intro}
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
