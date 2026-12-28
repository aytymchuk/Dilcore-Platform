import { expect, test } from 'vitest'

import { validateTenant } from './tenantSchema'

test.each([
  ['', '', 'name', 'Name is required.'],
  ['   ', '', 'name', 'Name is required.'],
  ['a', '', 'name', 'Name must be at least 2 characters.'],
  ['a'.repeat(101), '', 'name', 'Name cannot be longer than 100 characters.'],
  ['--', '', 'name', 'Name needs at least one letter (a–z) or digit.'],
  ['Acme', 'd'.repeat(501), 'description', 'Description cannot be longer than 500 characters.'],
])('ValidateTenant_Invalid%#_SaysWhy', (name, description, field, message) => {
  // Act
  const { errors } = validateTenant({ name, description })

  // Assert
  expect(errors[field]).toEqual([message])
})

test('ValidateTenant_AtTheLimits_IsTrimmedAndAccepted', () => {
  // Act
  const result = validateTenant({
    name: ` ${'a'.repeat(100)} `,
    description: ` ${'d'.repeat(500)} `,
  })

  // Assert
  expect(result.errors).toEqual({})
  expect(result.value).toEqual({ name: 'a'.repeat(100), description: 'd'.repeat(500) })
})
