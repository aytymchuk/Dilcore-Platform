import { z } from 'zod'

import { RequestError } from '@/shared/data/RequestError'
import type { ApiClient } from '@/shared/http/apiClient'
import type { Mediator } from '@/shared/mediator/mediator'
import { defineCommand, defineQuery } from '@/shared/mediator/requestType'
import type { AppError, Blockers } from '@/shared/result/result'
import { workspacePath } from '@/shared/tenancy/workspacePath'

const entitySchema = z.object({
  id: z.string(),
  // Text, because it has more digits than a number in the browser can hold.
  eTag: z.string(),
  schemaName: z.string(),
  name: z.string(),
  description: z.string().nullish(),
  tags: z.array(z.string()),
  baseOnly: z.boolean(),
  fieldCount: z.number(),
  basedOn: z.object({ id: z.string(), name: z.string() }).nullish(),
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
}

// Someone else saved after the version that the change is based on.
function isOutdatedError({ status }: AppError) {
  return status === 409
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

export const updateEntity = defineCommand<EntityChange, Entity>('blueprints/updateEntity', {
  showsFieldErrors: true,
  failureTitle: 'Changes were not saved',
  isShownByForm: isOutdatedError,
})

export const deleteEntity = defineCommand<Address, z.infer<typeof deletedSchema>>(
  'blueprints/deleteEntity',
  { failureTitle: 'Entity was not deleted', isShownByForm: isBlockedError },
)

function entityPath({ workspace, id }: Address) {
  return `${workspacePath(workspace)}/entities/${encodeURIComponent(id)}`
}

export function registerEntity(mediator: Mediator, { bff }: { bff: ApiClient }) {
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
