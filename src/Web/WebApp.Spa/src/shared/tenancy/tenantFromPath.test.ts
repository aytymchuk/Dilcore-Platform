import { expect, test } from 'vitest'

import { tenantFromPath } from './tenantFromPath'

test.each([
  ['WorkspaceRoot', '/workspaces/acme', 'acme'],
  ['NestedPage', '/workspaces/acme/settings', 'acme'],
  ['UpperCasePrefix', '/Workspaces/acme/', 'acme'],
  ['EncodedName', '/workspaces/%61cme', 'acme'],
  ['MalformedEscape', '/workspaces/100%', '100%'],
  ['Home', '/', undefined],
  ['PrefixOnly', '/workspaces', undefined],
  ['OtherPage', '/register/acme', undefined],
])('TenantFromPath_%s_ReturnsExpected', (_, path, expected) => {
  // Act & Assert
  expect(tenantFromPath(path)).toBe(expected)
})
