import { z } from 'zod'

import { isTakenEntityError } from '@/shared/blueprints/entityTexts'
import type { ApiClient } from '@/shared/http/apiClient'
import type { Mediator } from '@/shared/mediator/mediator'
import { defineCommand, defineQuery } from '@/shared/mediator/requestType'
import { workspacePath } from '@/shared/tenancy/workspacePath'

const createdSchema = z.object({ id: z.string() })

const basesSchema = z.object({
  items: z.array(z.object({ id: z.string(), name: z.string(), fieldCount: z.number() })),
})

export type NewEntity = {
  name: string
  // Left out when the API is to make it from the name.
  schemaName?: string
  description: string
  baseOnly: boolean
  basedOn?: string
}

export const createEntity = defineCommand<
  NewEntity & { workspace: string },
  z.infer<typeof createdSchema>
>('blueprints/createEntity', {
  showsFieldErrors: true,
  failureTitle: 'Entity was not created',
  isShownByForm: isTakenEntityError,
})

// What another entity can be based on.
export const getEntityBases = defineQuery<string, z.infer<typeof basesSchema>>(
  'blueprints/getEntityBases',
)

export function registerCreateEntity(mediator: Mediator, { bff }: { bff: ApiClient }) {
  mediator.register(createEntity, ({ workspace, ...entity }, signal) =>
    bff.post(`${workspacePath(workspace)}/entities`, entity, createdSchema, signal),
  )
  mediator.register(getEntityBases, (workspace, signal) =>
    bff.get(`${workspacePath(workspace)}/entity-bases`, basesSchema, signal),
  )
}
