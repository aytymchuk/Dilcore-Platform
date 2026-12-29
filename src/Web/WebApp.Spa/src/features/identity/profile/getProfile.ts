import { z } from 'zod'

import type { ApiClient } from '@/shared/http/apiClient'
import type { Mediator } from '@/shared/mediator/mediator'
import { defineQuery } from '@/shared/mediator/requestType'
import { type AppError, type Result, success } from '@/shared/result/result'

const profileSchema = z.object({
  id: z.string(),
  email: z.string(),
  firstName: z.string(),
  lastName: z.string(),
})

export type Profile = z.infer<typeof profileSchema>

// `null` is a signed-in person who has not registered yet.
export const getProfile = defineQuery<void, Profile | null>('identity/getProfile')

// The code tells it apart from a 404 for a wrong address.
function isUnregistered({ status, code }: AppError) {
  return status === 404 && code === 'NOT_FOUND'
}

function orUnregistered(result: Result<Profile>): Result<Profile | null> {
  const isMissing = !result.ok && result.errors.some(isUnregistered)

  return isMissing ? success(null) : result
}

export function registerProfile(mediator: Mediator, { api }: { api: ApiClient }) {
  mediator.register(getProfile, async (_, signal) =>
    orUnregistered(await api.get('/users/me', profileSchema, signal)),
  )
}
