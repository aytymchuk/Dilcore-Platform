import { z } from 'zod'

import type { ApiClient } from '@/shared/http/apiClient'
import type { Mediator } from '@/shared/mediator/mediator'
import { defineCommand } from '@/shared/mediator/requestType'

import type { Registration } from './registrationSchema'

const registeredSchema = z.object({ id: z.string() })

export const registerUser = defineCommand<Registration, z.infer<typeof registeredSchema>>(
  'identity/registerUser',
  { showsFieldErrors: true, failureTitle: 'Registration was not completed' },
)

export function registerRegistration(mediator: Mediator, { api }: { api: ApiClient }) {
  mediator.register(registerUser, (input, signal) =>
    api.post('/users/register', input, registeredSchema, signal),
  )
}
