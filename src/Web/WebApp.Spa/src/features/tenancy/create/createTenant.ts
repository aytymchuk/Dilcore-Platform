import { z } from 'zod'

import type { ApiClient } from '@/shared/http/apiClient'
import type { Mediator } from '@/shared/mediator/mediator'
import { defineCommand } from '@/shared/mediator/requestType'

import type { NewTenant } from './tenantSchema'

const createdSchema = z.object({ systemName: z.string() })

export const createTenant = defineCommand<NewTenant, z.infer<typeof createdSchema>>(
  'tenancy/createTenant',
  { showsFieldErrors: true, failureTitle: 'Workspace was not created' },
)

export function registerCreateTenant(mediator: Mediator, { api }: { api: ApiClient }) {
  mediator.register(createTenant, (input, signal) =>
    api.post('/tenants', input, createdSchema, signal),
  )
}
