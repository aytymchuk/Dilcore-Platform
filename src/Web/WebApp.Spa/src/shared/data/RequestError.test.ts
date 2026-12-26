import { expect, test } from 'vitest'

import { RequestError } from './RequestError'

test.each([
  ['NoErrors', [], 'Something went wrong.'],
  ['EmptyMessage', [{ code: 'X', message: '' }], 'Something went wrong.'],
  ['Message', [{ code: 'X', message: 'Name taken' }], 'Name taken'],
])('RequestError_%s_HasReadableMessage', (_, errors, message) => {
  // Act & Assert
  expect(new RequestError(errors).message).toBe(message)
})
