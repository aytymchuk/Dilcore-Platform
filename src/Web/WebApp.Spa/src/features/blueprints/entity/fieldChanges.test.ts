import { expect, test } from 'vitest'

import { countText, diffFields } from './fieldChanges'
import { addField, fromSaved, moveField, removeField, updateField } from './fieldDraft'
import { newDraftField, savedField, savedFields } from './fieldSamples'

const base = fromSaved(savedFields)

test('DiffFields_NothingChanged_CountsNothing', () => {
  // Act
  const diff = diffFields(base, base)

  // Assert
  expect(diff).toMatchObject({ added: 0, changed: 0, removed: 0, isDirty: false })
})

test('DiffFields_NewNestedFields_CountsEachAndTagsThem', () => {
  // Arrange
  const group = newDraftField('Extra', { type: 'Object', fields: [newDraftField('Inner')] })

  // Act
  const diff = diffFields(base, addField(base, null, group))

  // Assert
  expect(diff.added).toBe(2)
  expect(diff.status.get('new:Inner')).toBe('new')
})

test('DiffFields_EditedNestedField_TagsOnlyIt', () => {
  // Act
  const diff = diffFields(base, updateField(base, 'saved:delivery.city', { name: 'Town' }))

  // Assert
  expect(diff.changed).toBe(1)
  expect(diff.status.get('saved:delivery.city')).toBe('changed')
  expect(diff.status.has('saved:delivery')).toBe(false)
})

test('DiffFields_RemovedGroup_CountsWhatIsInIt', () => {
  // Act
  const diff = diffFields(base, removeField(base, 'saved:delivery'))

  // Assert
  expect(diff).toMatchObject({ removed: 3, isDirty: true })
})

test.each([
  ['saved:total', -1],
  ['saved:number', 1],
])('DiffFields_%sMoved_TagsOnlyIt', (key, offset) => {
  // Act
  const diff = diffFields(base, moveField(base, key, offset))

  // Assert
  expect([...diff.status]).toEqual([[key, 'changed']])
})

test('DiffFields_MovedToTheEnd_TagsOnlyTheMovedOne', () => {
  // Arrange
  const many = fromSaved(['A1', 'B1', 'C1', 'D1'].map((name) => savedField(name)))
  const moved = [1, 1, 1].reduce((fields, step) => moveField(fields, 'saved:a1', step), many)

  // Act
  const diff = diffFields(many, moved)

  // Assert
  expect([...diff.status.keys()]).toEqual(['saved:a1'])
})

test('DiffFields_MovedAndBack_IsNotDirty', () => {
  // Arrange
  const moved = moveField(moveField(base, 'saved:total', -1), 'saved:total', 1)

  // Act & Assert
  expect(diffFields(base, moved).isDirty).toBe(false)
})

test('DiffFields_RemovedAndAdded_IsBoth', () => {
  // Arrange
  const draft = addField(removeField(base, 'saved:total'), null, newDraftField('Total'))

  // Act & Assert
  expect(diffFields(base, draft)).toMatchObject({ added: 1, removed: 1, changed: 0 })
})

test.each([
  [1, 1, 0, 'Not saved yet: 1 field added, 1 changed'],
  [2, 0, 0, 'Not saved yet: 2 fields added'],
  [0, 1, 0, 'Not saved yet: 1 field changed'],
  [0, 0, 3, 'Not saved yet: 3 fields removed'],
  [0, 2, 1, 'Not saved yet: 2 fields changed, 1 removed'],
])('CountText_%s_%s_%s_SaysWhatIsNotSaved', (added, changed, removed, text) => {
  // Act & Assert
  expect(countText({ added, changed, removed })).toBe(text)
})
