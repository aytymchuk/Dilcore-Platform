import { expect, test } from 'vitest'

import {
  addField,
  childrenOf,
  findField,
  fromSaved,
  moveField,
  removeField,
  updateField,
} from './fieldDraft'
import { newDraftField, savedFields } from './fieldSamples'

const fields = fromSaved(savedFields)
const names = (list: { name: string }[]) => list.map((field) => field.name)

test('FromSaved_NestedFields_AreKeyedByTheirPath', () => {
  // Act & Assert
  expect(fields[2].fields[1].key).toBe('saved:delivery.city')
  expect(fields[2].fields[1].saved).toBe('city')
  expect(fields[0].description).toBe('On the invoice')
  expect(fields[1].description).toBe('')
})

test('AddField_WithoutAParent_GoesToTheEndOfTheTopLevel', () => {
  // Act
  const added = addField(fields, null, newDraftField('Extra'))

  // Assert
  expect(names(added)).toEqual(['Number', 'Total', 'Delivery', 'Extra'])
})

test('AddField_IntoAGroup_GoesToTheEndOfIt', () => {
  // Act
  const added = addField(fields, 'saved:delivery', newDraftField('Extra'))

  // Assert
  expect(names(added[2].fields)).toEqual(['Street', 'City', 'Extra'])
})

test('UpdateField_NestedField_ChangesOnlyIt', () => {
  // Act
  const updated = updateField(fields, 'saved:delivery.city', { name: 'Town' })

  // Assert
  expect(names(updated[2].fields)).toEqual(['Street', 'Town'])
  expect(names(fields[2].fields)).toEqual(['Street', 'City'])
})

test('RemoveField_NestedField_LeavesTheRest', () => {
  // Act
  const removed = removeField(fields, 'saved:delivery.street')

  // Assert
  expect(names(removed[2].fields)).toEqual(['City'])
})

test.each([
  [-1, ['Total', 'Number', 'Delivery'], 'saved:total'],
  [1, ['Total', 'Number', 'Delivery'], 'saved:number'],
])('MoveField_By%s_SwapsWithItsNeighbour', (offset, expected, key) => {
  // Act
  const moved = moveField(fields, key, offset)

  // Assert
  expect(names(moved)).toEqual(expected)
  expect(findField(moved, key)?.field.moved).toBe(true)
})

test('MoveField_PastTheEnd_ChangesNothing', () => {
  // Act & Assert
  expect(moveField(fields, 'saved:number', -1)).toEqual(fields)
})

test('MoveField_NestedField_StaysInItsGroup', () => {
  // Act
  const moved = moveField(fields, 'saved:delivery.city', -1)

  // Assert
  expect(names(moved[2].fields)).toEqual(['City', 'Street'])
})

test('FindField_NestedField_SaysWhereItIs', () => {
  // Act
  const found = findField(fields, 'saved:delivery.city')

  // Assert
  expect(found).toMatchObject({ depth: 2, index: 1 })
  expect(found?.parent?.name).toBe('Delivery')
  expect(findField(fields, 'nothing')).toBeUndefined()
})

test('ChildrenOf_FieldThatIsNoLongerAGroup_HasNone', () => {
  // Arrange
  const group = fields[2]

  // Act & Assert
  expect(childrenOf({ ...group, type: 'String' })).toEqual([])
  expect(childrenOf(group)).toHaveLength(2)
})
