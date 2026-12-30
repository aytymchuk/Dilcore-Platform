import { expect, test } from 'vitest'

import { addField, fromSaved, removeField, updateField } from './fieldDraft'
import { assignNames } from './fieldNames'
import { fieldsPayload } from './fieldPayload'
import { newDraftField, savedFields } from './fieldSamples'

const base = fromSaved(savedFields)

function payloadOf(draft: typeof base) {
  return fieldsPayload(draft, assignNames(base, draft))
}

test('FieldsPayload_SavedFields_KeepTheirSchemaNames', () => {
  // Act
  const payload = payloadOf(base)

  // Assert
  expect(payload[0]).toEqual({
    schemaName: 'number',
    name: 'Number',
    type: 'Identifier',
    description: 'On the invoice',
  })
  expect(payload[2].fields?.map((field) => field.schemaName)).toEqual(['street', 'city'])
  expect(payload[1]).toEqual({ schemaName: 'total', name: 'Total', type: 'Number' })
})

test('FieldsPayload_NewField_HasNoSchemaNameUnlessItIsNeeded', () => {
  // Arrange
  const typed = newDraftField('Cena ł', { schemaName: 'price', description: '  Gross  ' })
  const plain = addField(base, null, newDraftField(' Notes '))

  // Act
  const payload = payloadOf(addField(plain, null, typed))

  // Assert
  expect(payload[3]).toEqual({ name: 'Notes', type: 'String' })
  expect(payload[4]).toEqual({
    schemaName: 'price',
    name: 'Cena ł',
    type: 'String',
    description: 'Gross',
  })
})

test('FieldsPayload_ReplacedField_SendsTheNumberedName', () => {
  // Arrange
  const draft = addField(removeField(base, 'saved:total'), null, newDraftField('Total'))

  // Act & Assert
  expect(payloadOf(draft).at(-1)?.schemaName).toBe('total2')
})

test('FieldsPayload_GroupTurnedIntoText_SendsNoFields', () => {
  // Arrange
  const group = newDraftField('Extra', { type: 'Object', fields: [newDraftField('Inner')] })
  const draft = updateField(addField(base, null, group), group.key, { type: 'String' })

  // Act & Assert
  expect(payloadOf(draft).at(-1)).toEqual({ name: 'Extra', type: 'String' })
})
