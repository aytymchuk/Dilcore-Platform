import type { ApiClient } from '@/shared/http/apiClient'
import type { Mediator } from '@/shared/mediator/mediator'

import { registerEntityRequests } from './entity'
import { registerRelationships } from './relationships'

export function registerEntity(mediator: Mediator, services: { bff: ApiClient }) {
  registerEntityRequests(mediator, services)
  registerRelationships(mediator, services)
}
