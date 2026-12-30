import type { QueryClient } from '@tanstack/react-query'
import { z } from 'zod'

import type { ApiClient } from '@/shared/http/apiClient'
import type { Mediator } from '@/shared/mediator/mediator'
import { defineQuery } from '@/shared/mediator/requestType'
import { workspacePath } from '@/shared/tenancy/workspacePath'

const entitySchema = z.object({
  id: z.string(),
  schemaName: z.string(),
  name: z.string(),
  description: z.string().nullish(),
  tags: z.array(z.string()),
  fieldCount: z.number(),
  connectsTo: z.array(z.string()),
  // The two entities that an entity in between joins. Empty for any other.
  connects: z.array(z.string()),
  baseOnly: z.boolean(),
})

const entityPageSchema = z.object({
  items: z.array(entitySchema),
  totalCount: z.number(),
  pageSize: z.number(),
})

export type Entity = z.infer<typeof entitySchema>

export type EntityPage = z.infer<typeof entityPageSchema>

type Input = { tenant: string; page: number }

export const getEntities = defineQuery<Input, EntityPage>('blueprints/getEntities')

// The list is wrong once an entity is created, changed or deleted.
export function refreshEntities(queryClient: QueryClient) {
  queryClient.removeQueries({ queryKey: [getEntities.name] })
}

export function registerEntities(mediator: Mediator, { bff }: { bff: ApiClient }) {
  mediator.register(getEntities, ({ tenant, page }, signal) =>
    bff.get(`${workspacePath(tenant)}/entities?page=${page}`, entityPageSchema, signal),
  )
}
