import { relationshipSchemaName } from '@/shared/blueprints/schemaName'

// What the API makes the schema name of a relationship side from.
export type SideSchema = {
  // The schema name of the related entity. Nothing until it is known.
  related?: string
  isMany: boolean
  // The schema names in use on the entity of the side and along its chain, in small letters.
  taken: string[]
}

// The name that the API gives a side whose schema name is not typed.
export function suggestedSchemaName({ related, isMany, taken }: SideSchema) {
  if (related === undefined) {
    return ''
  }

  const used = new Set(taken)
  let candidate = relationshipSchemaName(related, isMany)
  for (let number = 2; used.has(candidate.toLowerCase()); number += 1) {
    candidate = relationshipSchemaName(related, isMany, number)
  }

  return candidate
}
