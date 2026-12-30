import type { DraftField, SavedField } from './fieldDraft'
import type { FieldType } from './fieldTypes'
import type { Relationship } from './relationships'

// Fields that the tests of the fields start from.
export function savedField(
  name: string,
  type: FieldType = 'String',
  more: Partial<SavedField> = {},
): SavedField {
  const schemaName = name.charAt(0).toLowerCase() + name.slice(1).replaceAll(' ', '')

  return { schemaName, name, type, description: null, fields: null, ...more }
}

export const savedFields: SavedField[] = [
  savedField('Number', 'Identifier', { description: 'On the invoice' }),
  savedField('Total', 'Number'),
  savedField('Delivery', 'Object', { fields: [savedField('Street'), savedField('City')] }),
]

export function newDraftField(name: string, more: Partial<DraftField> = {}): DraftField {
  const key = `new:${name}`

  return { key, schemaName: '', name, type: 'String', description: '', fields: [], ...more }
}

// A base with its fields, as the entity that is based on it is answered.
export function baseOf(
  id: string,
  name: string,
  fields: SavedField[] = [],
  relationships: Relationship[] = [],
) {
  return { id, name, fields, relationships }
}

export const contact = baseOf('c', 'Contact', [
  savedField('Name'),
  savedField('Email'),
  savedField('Address', 'Object', { fields: [savedField('Street')] }),
])
