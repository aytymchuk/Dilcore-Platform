import { z } from 'zod'

import type { ApiClient } from '@/shared/http/apiClient'
import type { Mediator } from '@/shared/mediator/mediator'
import { defineQuery } from '@/shared/mediator/requestType'
import { type AppError, type Result, success } from '@/shared/result/result'

const tenantSchema = z.object({
  name: z.string(),
  systemName: z.string(),
  description: z.string().nullish(),
})

export type CurrentTenant = z.infer<typeof tenantSchema>

// `null` is a workspace that does not exist or that the person may not open.
export const getCurrentTenant = defineQuery<string, CurrentTenant | null>(
  'tenancy/getCurrentTenant',
)

// Unknown, forbidden and missing. The codes tell them apart from a wrong address.
const unavailable = ['400 TENANT_NOT_RESOLVED', '403 FORBIDDEN', '404 NOT_FOUND']

function isUnavailable({ status, code }: AppError) {
  return unavailable.includes(`${status} ${code}`)
}

// The answer has to be about the workspace in the address.
function forTenant(result: Result<CurrentTenant>, asked: string): Result<CurrentTenant | null> {
  if (result.ok) {
    const isAsked = result.value.systemName.toLowerCase() === asked.toLowerCase()

    return isAsked ? result : success(null)
  }

  return result.errors.some(isUnavailable) ? success(null) : result
}

export function registerCurrentTenant(mediator: Mediator, { api }: { api: ApiClient }) {
  // The API client takes the tenant from the address and sends it as `x-tenant`.
  mediator.register(getCurrentTenant, async (tenant, signal) =>
    forTenant(await api.get('/tenants/current', tenantSchema, signal), tenant),
  )
}
