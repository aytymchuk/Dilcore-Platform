import { z } from 'zod'

import type { ApiClient } from '@/shared/http/apiClient'
import type { Mediator } from '@/shared/mediator/mediator'
import { defineQuery } from '@/shared/mediator/requestType'
import { type AppError, type Result, success } from '@/shared/result/result'
import { workspacePath } from '@/shared/tenancy/workspacePath'

const answerSchema = z.object({ tenant: z.string(), permissions: z.array(z.string()) })

type Answer = z.infer<typeof answerSchema>

// The permissions of the current user in the workspace asked about.
export const getPermissions = defineQuery<string, string[]>('identity/getPermissions')

// Unknown, forbidden and missing workspaces grant nothing.
const unavailable = ['400 TENANT_NOT_RESOLVED', '403 FORBIDDEN']

function isUnavailable({ status, code }: AppError) {
  return unavailable.includes(`${status} ${code}`)
}

// The answer has to be about the workspace in the address.
function forTenant(result: Result<Answer>, asked: string): Result<string[]> {
  if (result.ok) {
    const isAsked = result.value.tenant.toLowerCase() === asked.toLowerCase()

    return success(isAsked ? result.value.permissions : [])
  }

  return result.errors.some(isUnavailable) ? success([]) : result
}

export function registerPermissions(mediator: Mediator, { bff }: { bff: ApiClient }) {
  mediator.register(getPermissions, async (tenant, signal) => {
    if (tenant) {
      const path = `${workspacePath(tenant)}/permissions`

      return forTenant(await bff.get(path, answerSchema, signal), tenant)
    }

    return success([])
  })
}
