import { z } from 'zod'

import { RequestError } from '@/shared/data/RequestError'
import type { ApiClient } from '@/shared/http/apiClient'
import type { Mediator } from '@/shared/mediator/mediator'
import { defineCommand, defineQuery } from '@/shared/mediator/requestType'
import type { AppError, Blockers } from '@/shared/result/result'
import { workspacePath } from '@/shared/tenancy/workspacePath'

import type { SavedField } from './fieldDraft'
import type { SentField } from './fieldPayload'
import { fieldTypeNames } from './fieldTypes'
import { relationshipSchema } from './relationshipSchema'

const fieldSchema: z.ZodType<SavedField> = z.lazy(() =>
  z.object({
    schemaName: z.string(),
    name: z.string(),
    type: z.enum(fieldTypeNames),
    description: z.string().nullish(),
    fields: z.array(fieldSchema).nullish(),
  }),
)

const namedSchema = z.object({ id: z.string(), name: z.string() })

// An entity based on this one, with what its relationships are called.
const derivedSchema = namedSchema.extend({
  // The entity it is directly based on.
  basedOnId: z.string().nullish(),
  relationships: z
    .array(z.object({ schemaName: z.string(), name: z.string().nullish() }))
    .default([]),
})

// An entity that this one is based on, with its own fields and relationships.
const baseSchema = namedSchema.extend({
  fields: z.array(fieldSchema),
  relationships: z.array(relationshipSchema),
})

export const entitySchema = z.object({
  id: z.string(),
  // Text, because it has more digits than a number in the browser can hold.
  eTag: z.string(),
  schemaName: z.string(),
  name: z.string(),
  description: z.string().nullish(),
  tags: z.array(z.string()),
  baseOnly: z.boolean(),
  fieldCount: z.number(),
  fields: z.array(fieldSchema),
  // Schema name paths of removed fields, which a new field cannot take.
  retiredFieldPaths: z.array(z.string()).nullish(),
  // Its name is empty when that base cannot be read.
  basedOn: namedSchema.nullish(),
  // The nearest first: the base, its base and so on.
  bases: z.array(baseSchema),
  // A base could not be read, so something from it is missing.
  basesIncomplete: z.boolean(),
  // The entities that are based on this one, at every level.
  derived: z.array(derivedSchema),
  // They could not be read, so `derived` does not list them.
  derivedIncomplete: z.boolean().default(false),
  relationships: z.array(relationshipSchema),
  // The two entities that an entity in between joins. Empty for any other.
  connects: z.array(z.string()),
})

const deletedSchema = z.object({ id: z.string() })

export type Entity = z.infer<typeof entitySchema>

type Address = { workspace: string; id: string }

export type EntityChange = Address & {
  eTag: string
  name: string
  description: string
  tags: string[]
  baseOnly: boolean
  // The whole tree. Without it the fields are kept as they are.
  fields?: SentField[]
}

// Someone else saved after the version that the change is based on.
// Other conflicts, such as a busy model or a taken name, leave the version as it is.
export function isOutdatedError({ status, code }: AppError) {
  return status === 409 && code === 'CONFLICT'
}

function isBlockedError({ blockers }: AppError) {
  return blockers !== undefined
}

function errorsOf(error: Error | null) {
  return error instanceof RequestError ? error.errors : []
}

export function isOutdated(error: Error | null) {
  return errorsOf(error).some(isOutdatedError)
}

export function isMissing(error: Error | null) {
  return errorsOf(error).some(({ status }) => status === 404)
}

export function blockersOf(error: Error | null): Blockers | undefined {
  return errorsOf(error).find(isBlockedError)?.blockers
}

export const getEntity = defineQuery<Address, Entity>('blueprints/getEntity')

// Only this entity's: the key without the id would reach every entity of the workspace.
export function entityKey(workspace: string, id: string) {
  return [getEntity.name, workspace, { workspace, id }]
}

export const updateEntity = defineCommand<EntityChange, Entity>('blueprints/updateEntity', {
  showsFieldErrors: true,
  failureTitle: 'Changes were not saved',
  isShownByForm: isOutdatedError,
})

export const deleteEntity = defineCommand<Address, z.infer<typeof deletedSchema>>(
  'blueprints/deleteEntity',
  { failureTitle: 'Entity was not deleted', isShownByForm: isBlockedError },
)

export function entityPath({ workspace, id }: Address) {
  return `${workspacePath(workspace)}/entities/${encodeURIComponent(id)}`
}

export function registerEntityRequests(mediator: Mediator, { bff }: { bff: ApiClient }) {
  mediator.register(getEntity, (address, signal) =>
    bff.get(entityPath(address), entitySchema, signal),
  )
  mediator.register(updateEntity, ({ workspace, id, ...change }, signal) =>
    bff.put(entityPath({ workspace, id }), change, entitySchema, signal),
  )
  mediator.register(deleteEntity, (address, signal) =>
    bff.delete(entityPath(address), deletedSchema, signal),
  )
}
