import { childrenOf, type DraftField } from './fieldDraft'
import type { FieldName } from './fieldNames'
import { type FieldType, holdsFields } from './fieldTypes'

export type SentField = {
  schemaName?: string
  name: string
  type: FieldType
  description?: string
  fields?: SentField[]
}

// The whole tree, as PUT of the entity takes it.
export function fieldsPayload(fields: DraftField[], names: Map<string, FieldName>): SentField[] {
  return fields.map((field) => {
    const schemaName = names.get(field.key)?.sent
    const description = field.description.trim()

    return {
      ...(schemaName && { schemaName }),
      name: field.name.trim(),
      type: field.type,
      ...(description && { description }),
      ...(holdsFields(field.type) && { fields: fieldsPayload(childrenOf(field), names) }),
    }
  })
}
