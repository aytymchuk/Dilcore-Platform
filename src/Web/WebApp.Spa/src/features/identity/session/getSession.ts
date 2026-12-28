import { z } from 'zod'

import type { ApiClient } from '@/shared/http/apiClient'
import type { Mediator } from '@/shared/mediator/mediator'
import { defineQuery } from '@/shared/mediator/requestType'

const sessionSchema = z.object({
  name: z.string(),
  email: z.string(),
  firstName: z.string(),
  lastName: z.string(),
})

export type Session = z.infer<typeof sessionSchema>

export const getSession = defineQuery<void, Session>('identity/getSession')

export function registerSession(mediator: Mediator, { bff }: { bff: ApiClient }) {
  mediator.register(getSession, (_, signal) => bff.get('/session', sessionSchema, signal))
}
