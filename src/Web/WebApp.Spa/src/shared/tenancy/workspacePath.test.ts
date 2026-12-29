import { expect, test } from 'vitest'

import { workspacePath } from './workspacePath'

test.each([
  ['acme', '/workspaces/acme'],
  ['a b/c?d', '/workspaces/a%20b%2Fc%3Fd'],
])('workspacePath_%s_IsOneEncodedSegment', (name, path) => {
  // Act & Assert
  expect(workspacePath(name)).toBe(path)
})
