import { expect, test } from 'vitest'

import { validateWorkspaceTexts } from './workspaceTexts'

test.each([
  ['', '', 'name', 'Name is required.'],
  ['   ', '', 'name', 'Name is required.'],
  ['a', '', 'name', 'Name must be at least 2 characters.'],
  ['a'.repeat(101), '', 'name', 'Name cannot be longer than 100 characters.'],
  ['--', '', 'name', 'Name needs at least one letter (a–z) or digit.'],
  ['Acme', 'd'.repeat(501), 'description', 'Description cannot be longer than 500 characters.'],
])('ValidateWorkspaceTexts_Invalid%#_SaysWhy', (name, description, field, message) => {
  // Act
  const { errors } = validateWorkspaceTexts({ name, description })

  // Assert
  expect(errors[field]).toEqual([message])
})

test('ValidateWorkspaceTexts_AtTheLimits_IsTrimmedAndAccepted', () => {
  // Act
  const result = validateWorkspaceTexts({
    name: ` ${'a'.repeat(100)} `,
    description: ` ${'d'.repeat(500)} `,
  })

  // Assert
  expect(result.errors).toEqual({})
  expect(result.value).toEqual({ name: 'a'.repeat(100), description: 'd'.repeat(500) })
})
