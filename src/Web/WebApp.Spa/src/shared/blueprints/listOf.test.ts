import { expect, test } from 'vitest'

import { listOf } from './listOf'

test.each([
  [[], ''],
  [['A'], 'A'],
  [['A', 'B'], 'A and B'],
  [['A', 'B', 'C'], 'A, B and C'],
])('ListOf_%s_IsJoinedWithAnd', (names, text) => {
  // Act & Assert
  expect(listOf(names)).toBe(text)
})
