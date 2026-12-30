import { z } from 'zod'

import { isTakenEntityError } from '@/shared/blueprints/entityTexts'
import type { ApiClient } from '@/shared/http/apiClient'
import type { Mediator } from '@/shared/mediator/mediator'
import { defineCommand, defineQuery } from '@/shared/mediator/requestType'
import type { AppError } from '@/shared/result/result'
import { workspacePath } from '@/shared/tenancy/workspacePath'

import { type Entity, entityPath, entitySchema, isOutdatedError } from './entity'
import { relationshipSchema } from './relationshipSchema'
import type { RelationshipType } from './relationshipSentences'

export type Relationship = z.infer<typeof relationshipSchema>

const relatableSchema = z.object({
  items: z.array(z.object({ id: z.string(), name: z.string() })),
})

const removedSchema = z.object({ schemaName: z.string() })

type Address = { workspace: string; id: string }

export type NewRelationship = {
  type: RelationshipType
  entityId: string
  schemaName: string
  name: string
  description: string
  reverseSchemaName: string
  reverseName: string
  reverseDescription: string
}

export type RelationshipChange = Pick<
  NewRelationship,
  'name' | 'description' | 'reverseName' | 'reverseDescription'
> & { eTag: string }

// What the API refuses about one of the two names or schema names. "Related" is the other side.
export const refusalFields = {
  RELATIONSHIP_NAME_TAKEN: 'name',
  RELATED_RELATIONSHIP_NAME_TAKEN: 'reverseName',
  RELATIONSHIP_SCHEMA_NAME_RETIRED: 'schemaName',
  RELATED_RELATIONSHIP_SCHEMA_NAME_RETIRED: 'reverseSchemaName',
} as const

export function isRefusedSide({ code }: AppError) {
  return code in refusalFields
}

function isShownByChange(error: AppError) {
  return isRefusedSide(error) || isOutdatedError(error)
}

export const addRelationship = defineCommand<Address & { relationship: NewRelationship }, Entity>(
  'blueprints/addRelationship',
  {
    showsFieldErrors: true,
    failureTitle: 'Could not add the relationship',
    isShownByForm: isRefusedSide,
  },
)

export const updateRelationship = defineCommand<
  Address & { schemaName: string; change: RelationshipChange },
  Entity
>('blueprints/updateRelationship', {
  showsFieldErrors: true,
  failureTitle: 'Could not save the relationship',
  isShownByForm: isShownByChange,
})

export const removeRelationship = defineCommand<
  Address & { schemaName: string },
  z.infer<typeof removedSchema>
>('blueprints/removeRelationship', { failureTitle: 'Could not remove the relationship' })

// What creating an entity in between sends: the entity, with a relationship to each of the two.
export type BetweenEntity = {
  name: string
  schemaName: string
  relationships: NewRelationship[]
}

const createdSchema = z.object({ id: z.string() })

// A taken name of the entity is explained on the first step, at its name.
export const connectThroughEntity = defineCommand<
  { workspace: string; between: BetweenEntity },
  z.infer<typeof createdSchema>
>('blueprints/connectThroughEntity', {
  showsFieldErrors: true,
  failureTitle: 'Could not add the relationship',
  isShownByForm: isTakenEntityError,
})

// The entities that one can be connected with.
export const getRelatableEntities = defineQuery<string, z.infer<typeof relatableSchema>>(
  'blueprints/getRelatableEntities',
)

function relationshipsPath(address: Address) {
  return `${entityPath(address)}/relationships`
}

function relationshipPath(address: Address & { schemaName: string }) {
  return `${relationshipsPath(address)}/${encodeURIComponent(address.schemaName)}`
}

export function registerRelationships(mediator: Mediator, { bff }: { bff: ApiClient }) {
  mediator.register(getRelatableEntities, (workspace, signal) =>
    bff.get(`${workspacePath(workspace)}/entity-bases`, relatableSchema, signal),
  )
  mediator.register(addRelationship, ({ relationship, ...address }, signal) =>
    bff.post(relationshipsPath(address), relationship, entitySchema, signal),
  )
  mediator.register(connectThroughEntity, ({ workspace, between }, signal) => {
    const entity = { ...between, description: '', baseOnly: false, basedOn: null }

    return bff.post(`${workspacePath(workspace)}/entities`, entity, createdSchema, signal)
  })
  mediator.register(updateRelationship, ({ change, ...address }, signal) =>
    bff.put(relationshipPath(address), change, entitySchema, signal),
  )
  mediator.register(removeRelationship, (address, signal) =>
    bff.delete(relationshipPath(address), removedSchema, signal),
  )
}
