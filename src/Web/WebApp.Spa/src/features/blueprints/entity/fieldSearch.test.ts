import { expect, test } from 'vitest'

import { fromSaved } from './fieldDraft'
import { assignNames } from './fieldNames'
import { savedFields } from './fieldSamples'
import { matching } from './fieldSearch'

const fields = fromSaved(savedFields)
const names = assignNames(fields, fields)

test.each([
  ['TOTAL', ['saved:total']],
  ['city', ['saved:delivery', 'saved:delivery.city']],
  [' deliv ', ['saved:delivery']],
  ['nothing', []],
])('Matching_%s_HasTheMatchesAndWhatHoldsThem', (term, keys) => {
  // Act & Assert
  expect([...matching(fields, names, term)]).toEqual(keys)
})

test('Matching_SchemaName_IsFound', () => {
  // Arrange
  const named = new Map([['saved:total', { shown: 'grandSum', sent: undefined }]])

  // Act & Assert
  expect([...matching(fields, named, 'grands')]).toEqual(['saved:total'])
})
