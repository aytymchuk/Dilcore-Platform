import { expect, test } from 'vitest'

import { generateSchemaName, isSchemaName } from './schemaName'
import examples from './schemaNameExamples.json'

// The same examples are checked against the API's rules in Blueprints.Domain.Tests.
test.each(examples.generated)('GenerateSchemaName_$name_MatchesTheApi', ({ name, schemaName }) => {
  // Act & Assert
  expect(generateSchemaName(name)).toBe(schemaName)
})

test.each(examples.validity)(
  'IsSchemaName_$schemaName_MatchesTheApi',
  ({ schemaName, isValid }) => {
    // Act & Assert
    expect(isSchemaName(schemaName)).toBe(isValid)
  },
)
