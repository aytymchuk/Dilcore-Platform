import { expect, test } from 'vitest'

import { addField, fromSaved, removeField } from './fieldDraft'
import { localProblems } from './fieldProblems'
import { newDraftField, savedFields } from './fieldSamples'

const base = fromSaved(savedFields)

test.each([
  ['Object', 'Add at least one field to this group.'],
  ['Array', 'Add at least one field to this list.'],
] as const)('LocalProblems_%sWithoutFields_NeedsOne', (type, message) => {
  // Arrange
  const draft = addField(base, null, newDraftField('Extra', { type }))

  // Act & Assert
  expect(localProblems(base, draft).get('new:Extra')).toEqual({ other: [message] })
})

test('LocalProblems_SavedGroupEmptied_NeedsOne', () => {
  // Arrange
  const one = removeField(base, 'saved:delivery.street')
  const draft = removeField(one, 'saved:delivery.city')

  // Act & Assert
  expect([...localProblems(base, draft).keys()]).toEqual(['saved:delivery'])
})

test('LocalProblems_TypedNameOfARemovedField_IsRefused', () => {
  // Arrange
  const typed = newDraftField('Sum', { schemaName: 'Total' })
  const draft = addField(removeField(base, 'saved:total'), null, typed)

  // Act & Assert
  expect(localProblems(base, draft).get(typed.key)).toEqual({
    schemaName: ['This schema name belongs to a field you removed. Choose another one.'],
  })
})

test('LocalProblems_WholeDraft_HasNone', () => {
  // Act & Assert
  expect(localProblems(base, base).size).toBe(0)
})
