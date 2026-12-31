import type { QueryClient } from '@tanstack/react-query'
import { z } from 'zod'

import type { ApiClient } from '@/shared/http/apiClient'
import type { Mediator } from '@/shared/mediator/mediator'
import { defineQuery } from '@/shared/mediator/requestType'
import { success } from '@/shared/result/result'
import { workspacePath } from '@/shared/tenancy/workspacePath'

import { type Address, addressOf } from './pageSearch'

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
  // The entities based on this one, at every level.
  baseFor: z.array(z.string()),
})

const entityPageSchema = z.object({
  items: z.array(entitySchema),
  totalCount: z.number(),
  pageSize: z.number(),
  // The workspace has an entity, whether or not the search and filters find one.
  hasEntities: z.boolean(),
})

const tagsSchema = z.object({ tags: z.array(z.string()) })

export type Entity = z.infer<typeof entitySchema>

// With what was asked for, because a page kept while the next one loads answers an earlier question.
export type EntityPage = z.infer<typeof entityPageSchema> & { asked: Address }

type Input = Address & { tenant: string }

export const getEntities = defineQuery<Input, EntityPage>('blueprints/getEntities')

export const getEntityTags = defineQuery<{ tenant: string }, z.infer<typeof tagsSchema>>(
  'blueprints/getEntityTags',
)

// The list and its tags are wrong once an entity is created, changed or deleted.
export function refreshEntities(queryClient: QueryClient) {
  queryClient.removeQueries({ queryKey: [getEntities.name] })
  queryClient.removeQueries({ queryKey: [getEntityTags.name] })
}

export function registerEntities(mediator: Mediator, { bff }: { bff: ApiClient }) {
  mediator.register(getEntities, async ({ tenant, ...asked }, signal) => {
    const path = `${workspacePath(tenant)}/entities${addressOf(asked)}`
    const result = await bff.get(path, entityPageSchema, signal)

    return result.ok ? success({ ...result.value, asked }) : result
  })
  mediator.register(getEntityTags, ({ tenant }, signal) =>
    bff.get(`${workspacePath(tenant)}/entity-tags`, tagsSchema, signal),
  )
}
