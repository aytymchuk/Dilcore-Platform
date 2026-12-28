import { expect, test } from 'vitest'

import { validateRegistration } from './registrationSchema'

const valid = { email: 'ada@example.com', firstName: 'Ada', lastName: 'Lovelace' }
// 100 characters, the longest address the API accepts.
const longestEmail = `${'a'.repeat(88)}@example.com`

test.each([
  ['email', longestEmail],
  ['email', 'jürgen@localhost'],
  ['firstName', 'a'.repeat(50)],
  ['lastName', "Zoë O'Brien-Smith"],
])('ValidateRegistration_Allowed_%s_%s', (field, value) => {
  // Act
  const result = validateRegistration({ ...valid, [field]: value })

  // Assert
  expect(result.errors).toEqual({})
})

test.each([
  ['email', '', 'Email is required.'],
  ['email', `a${longestEmail}`, 'Email cannot be longer than 100 characters.'],
  ['email', 'ada.example.com', 'Enter a valid email address.'],
  ['email', '@example.com', 'Enter a valid email address.'],
  ['firstName', '   ', 'First name is required.'],
  ['firstName', 'a'.repeat(51), 'First name cannot be longer than 50 characters.'],
  ['lastName', '', 'Last name is required.'],
  ['lastName', 'a'.repeat(51), 'Last name cannot be longer than 50 characters.'],
  ['lastName', 'R2D2', 'Last name can have only letters, spaces, hyphens and apostrophes.'],
])('ValidateRegistration_Refused_%s_%s', (field, value, message) => {
  // Act
  const result = validateRegistration({ ...valid, [field]: value })

  // Assert
  expect(result.errors).toEqual({ [field]: [message] })
})

test('ValidateRegistration_SurroundingSpaces_AreRemoved', () => {
  // Act
  const result = validateRegistration({ ...valid, firstName: ' Ada ' })

  // Assert
  expect(result.value.firstName).toBe('Ada')
})
