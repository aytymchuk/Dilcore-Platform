import { isReservedSchemaName, relationshipSchemaName } from '@/shared/blueprints/schemaName'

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
  const isUsed = () => used.has(candidate.toLowerCase()) || isReservedSchemaName(candidate)
  for (let number = 2; isUsed(); number += 1) {
    candidate = relationshipSchemaName(related, isMany, number)
  }

  return candidate
}

// The name that the side will have: a typed one gets the suffix too.
export function finalSchemaName(value: string, isMany: boolean) {
  return value === '' ? '' : relationshipSchemaName(value, isMany)
}
