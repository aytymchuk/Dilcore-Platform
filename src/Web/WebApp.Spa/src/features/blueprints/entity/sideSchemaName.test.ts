import { expect, test } from 'vitest'

import { suggestedSchemaName } from './sideSchemaName'

test.each([
  [false, [], 'customerId'],
  [true, [], 'customerIds'],
  [false, ['customerid'], 'customer2Id'],
  [true, ['customerids', 'customer2ids'], 'customer3Ids'],
])('SuggestedSchemaName_Many%s_Taken%s_IsFree', (isMany, taken, expected) => {
  // Act & Assert
  expect(suggestedSchemaName({ related: 'customer', isMany, taken })).toBe(expected)
})

test('SuggestedSchemaName_RelatedNotKnownYet_IsEmpty', () => {
  // Act & Assert
  expect(suggestedSchemaName({ isMany: false, taken: [] })).toBe('')
})
