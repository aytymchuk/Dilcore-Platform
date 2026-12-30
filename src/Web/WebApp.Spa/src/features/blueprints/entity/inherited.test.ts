import { expect, test } from 'vitest'

import { baseOf, contact, savedField } from './fieldSamples'
import { inheritedFields, inheritedNameError } from './inherited'

const party = baseOf('y', 'Party', [savedField('Email')])

test.each(['email', 'EMAIL'])('inheritedNameError_NameOfABase_%s_NamesTheNearestBase', (name) => {
  // Act
  const message = inheritedNameError(name, [contact, party])

  // Assert
  expect(message).toBe('"Contact" already has a field with this schema name.')
})

test.each(['street', 'phone', ''])('inheritedNameError_NoTopLevelName_%s_IsAllowed', (name) => {
  // Act & Assert
  expect(inheritedNameError(name, [contact])).toBeUndefined()
})

test('inheritedFields_SameNameOnTwoLevels_KeepsTheKeysApart', () => {
  // Act
  const fields = inheritedFields([contact, party])

  // Assert: nearest base first.
  expect(fields.map(({ from }) => from)).toEqual(['Contact', 'Contact', 'Contact', 'Party'])
  expect(new Set(fields.map(({ field }) => field.key)).size).toBe(4)
  expect(fields.some(({ field }) => field.key.startsWith('saved:'))).toBe(false)
})
