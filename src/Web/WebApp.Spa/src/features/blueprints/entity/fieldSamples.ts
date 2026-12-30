import type { DraftField, SavedField } from './fieldDraft'
import type { FieldType } from './fieldTypes'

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
