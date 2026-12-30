import { expect, test } from 'vitest'

import { fromSaved } from './fieldDraft'
import { placeErrors } from './fieldErrorPlaces'
import { savedFields } from './fieldSamples'

const sent = fromSaved(savedFields)

test.each([
  ['fields[1]', 'saved:total', 'other'],
  ['fields[2].fields[1]', 'saved:delivery.city', 'other'],
  ['Fields[0].DisplayName', 'saved:number', 'name'],
  ['fields[2].Fields[0].SchemaName', 'saved:delivery.street', 'schemaName'],
  ['fields[0].Description', 'saved:number', 'description'],
  ['fields[2].fields', 'saved:delivery', 'other'],
  ['fields[2].Fields.Count', 'saved:delivery', 'other'],
  ['fields', '', 'other'],
  ['fields.Count', '', 'other'],
])('PlaceErrors_%s_IsOn%s', (key, field, member) => {
  // Act
  const { byKey, general } = placeErrors({ [key]: ['Wrong.'] }, sent)

  // Assert
  expect([...byKey]).toEqual([[field, { [member]: ['Wrong.'] }]])
  expect(general).toEqual({})
})

test.each(['DisplayName', 'fields[9]', 'fields[0].fields[0]'])(
  'PlaceErrors_%sWithoutAField_StaysGeneral',
  (key) => {
    // Act
    const { byKey, general } = placeErrors({ [key]: ['Wrong.'] }, sent)

    // Assert
    expect(byKey.size).toBe(0)
    expect(general).toEqual({ [key]: ['Wrong.'] })
  },
)

test('PlaceErrors_TwoMembersOfOneField_AreBothKept', () => {
  // Act
  const errors = { 'fields[0].DisplayName': ['A.'], 'fields[0].Type': ['B.'] }

  // Assert
  expect(placeErrors(errors, sent).byKey.get('saved:number')).toEqual({
    name: ['A.'],
    other: ['B.'],
  })
})
