import { z } from 'zod'

import type { ApiClient } from '@/shared/http/apiClient'
import type { Mediator } from '@/shared/mediator/mediator'
import { defineQuery } from '@/shared/mediator/requestType'

const tenantSchema = z.object({
  name: z.string(),
  systemName: z.string(),
  description: z.string().nullish(),
})

export type Tenant = z.infer<typeof tenantSchema>

export const getTenants = defineQuery<void, Tenant[]>('tenancy/getTenants')

export function registerTenantList(mediator: Mediator, { bff }: { bff: ApiClient }) {
  mediator.register(getTenants, (_, signal) =>
    bff.get('/workspaces', z.array(tenantSchema), signal),
  )
}
