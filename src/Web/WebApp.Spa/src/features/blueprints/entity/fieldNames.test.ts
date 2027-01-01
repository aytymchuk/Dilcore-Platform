import { expect, test } from 'vitest'

import { addField, fromSaved, removeField } from './fieldDraft'
import { assignNames, levelNames, needsTypedName, numbered } from './fieldNames'
import { newDraftField, savedField } from './fieldSamples'

const base = fromSaved([
  savedField('Price', 'Number'),
  savedField('Lines', 'Array', { fields: [savedField('Price', 'Number')] }),
])

test('AssignNames_RemovedAndAddedAgain_NumbersTheNewOne', () => {
  // Arrange
  const draft = addField(removeField(base, 'saved:price'), null, newDraftField('Price'))

  // Act
  const names = assignNames(base, draft)

  // Assert
  expect(names.get('new:Price')).toEqual({ shown: 'price2', sent: 'price2' })
})

test('AssignNames_NumberUsedBySavedOrDraftFields_TakesTheNextFree', () => {
  // Arrange
  const saved = fromSaved([savedField('Price'), savedField('Price2')])
  const removed = removeField(saved, 'saved:price')
  const typed = newDraftField('Other', { schemaName: 'price3' })
  const draft = addField(addField(removed, null, typed), null, newDraftField('Price'))

  // Act
  const names = assignNames(saved, draft)

  // Assert
  expect(names.get('new:Price')?.sent).toBe('price4')
})

// The API would number the generated name and hand back the removed field of that number.
// The API would number the generated name and hand back the removed field of that number.
test.each([
  ['Price', 'price2', 'price3'],
  ['Price', 'price12', 'price2'],
  ['Price 2', 'price22', 'price23'],
  ['a'.repeat(64), `${'a'.repeat(63)}2`, `${'a'.repeat(63)}3`],
])('AssignNames_RemovedNumberOf%s_%s_IsNumberedAndSent', (name, removed, sent) => {
  // Arrange
  const saved = fromSaved([savedField('Old', 'String', { schemaName: removed, name })])
  const draft = addField(removeField(saved, `saved:${removed}`), null, newDraftField(name))

  // Act
  const names = assignNames(saved, draft)

  // Assert
  expect(names.get(`new:${name}`)?.sent).toBe(sent)
})

test('AssignNames_RemovedNumberOfAKeptName_IsNumberedAndSent', () => {
  // Arrange
  const saved = fromSaved([savedField('Price'), savedField('Price2')])
  const draft = addField(removeField(saved, 'saved:price2'), null, newDraftField('Price'))

  // Act & Assert
  expect(assignNames(saved, draft).get('new:Price')?.sent).toBe('price3')
})

test('AssignNames_NameRetiredEarlier_IsNumberedPastEveryRetiredOne', () => {
  // Arrange: an earlier save removed price2, and price is removed now.
  const saved = fromSaved([savedField('Price', 'Number')])
  const draft = addField(removeField(saved, 'saved:price'), null, newDraftField('Price'))

  // Act
  const names = assignNames(saved, draft, ['Price2'])

  // Assert
  expect(names.get('new:Price')).toEqual({ shown: 'price3', sent: 'price3' })
})

test('AssignNames_RetiredNameWithItsNumberKept_TakesTheNextOne', () => {
  // Arrange
  const saved = fromSaved([savedField('Price', 'Number', { schemaName: 'price2' })])
  const draft = addField(saved, null, newDraftField('Price'))

  // Act & Assert
  expect(assignNames(saved, draft, ['price']).get('new:Price')?.sent).toBe('price3')
})

test.each([
  ['lines.price', 'price2', undefined],
  ['price', undefined, 'price2'],
])('AssignNames_Retired%s_CountsOnItsOwnLevelOnly', (retired, inGroup, atTop) => {
  // Arrange
  const saved = fromSaved([savedField('Lines', 'Array', { fields: [savedField('Name')] })])
  const nested = addField(saved, 'saved:lines', newDraftField('Price'))
  const draft = addField(nested, null, newDraftField('price', { key: 'new:top' }))

  // Act
  const names = assignNames(saved, draft, [retired])

  // Assert
  expect(names.get('new:Price')?.sent).toBe(inGroup)
  expect(names.get('new:top')?.sent).toBe(atTop)
})

test.each(['priceList', 'price1', 'price02', 'price2b', 'pric2'])(
  'AssignNames_Removed%s_LeavesPriceToTheApi',
  (removed) => {
    // Arrange
    const saved = fromSaved([savedField('Old', 'String', { schemaName: removed })])
    const draft = addField(removeField(saved, `saved:${removed}`), null, newDraftField('Price'))

    // Act & Assert
    expect(assignNames(saved, draft).get('new:Price')?.sent).toBeUndefined()
  },
)

test('AssignNames_RemovedNumberInAGroup_IsNumberedThereOnly', () => {
  // Arrange
  const group = savedField('Lines', 'Array', { fields: [savedField('Price2', 'Number')] })
  const saved = fromSaved([group])
  const removed = removeField(saved, 'saved:lines.price2')
  const inGroup = addField(removed, 'saved:lines', newDraftField('Price'))
  const draft = addField(inGroup, null, newDraftField('price', { key: 'new:top' }))

  // Act
  const names = assignNames(saved, draft)

  // Assert
  expect(names.get('new:Price')?.sent).toBe('price3')
  expect(names.get('new:top')?.sent).toBeUndefined()
})

test('AssignNames_TwoNewOnesAfterARemoval_GetTheirOwnNumbers', () => {
  // Arrange
  const removed = removeField(base, 'saved:price')
  const draft = addField(
    addField(removed, null, newDraftField('Price')),
    null,
    newDraftField('price', { key: 'new:second' }),
  )

  // Act
  const names = assignNames(base, draft)

  // Assert
  expect(names.get('new:Price')?.sent).toBe('price2')
  expect(names.get('new:second')?.sent).toBe('price3')
})

test('AssignNames_NoClash_LeavesTheNameToTheApi', () => {
  // Arrange
  const draft = addField(base, 'saved:lines', newDraftField('Unit price'))

  // Act
  const names = assignNames(base, draft)

  // Assert
  expect(names.get('new:Unit price')).toEqual({ shown: 'unitPrice', sent: undefined })
  expect(names.get('saved:lines.price')).toEqual({ shown: 'price', sent: 'price' })
})

test('AssignNames_RemovedOnAnotherLevel_DoesNotNumber', () => {
  // Arrange
  const draft = addField(removeField(base, 'saved:lines.price'), null, newDraftField('Cost'))

  // Act & Assert
  expect(assignNames(base, draft).get('new:Cost')?.sent).toBeUndefined()
})

test('AssignNames_NameWithOtherLetters_HasNoneToShow', () => {
  // Arrange
  const draft = addField(base, null, newDraftField('Cena brutto ł'))

  // Act & Assert
  expect(assignNames(base, draft).get('new:Cena brutto ł')).toEqual({
    shown: null,
    sent: undefined,
  })
})

test.each([
  ['Zamówienie', true],
  ['Order ١', true],
  ['2024 total', true],
  ['Type', true],
  ['Total', false],
  ['', false],
])('NeedsTypedName_%s_Is%s', (name, needed) => {
  // Act & Assert
  expect(needsTypedName(name)).toBe(needed)
})

test('LevelNames_OfAGroup_HasItsRemovedAndUsedNames', () => {
  // Arrange
  const draft = removeField(base, 'saved:lines.price')

  // Act
  const level = levelNames(base, draft, 'saved:lines')

  // Assert
  expect([...level.removed]).toEqual(['price'])
  expect([...level.used]).toEqual(['price'])
})

test('Numbered_LongName_StaysWithinTheLimit', () => {
  // Arrange
  const long = 'a'.repeat(64)

  // Act & Assert
  expect(numbered(long, new Set([long]))).toBe(`${'a'.repeat(63)}2`)
})

test.each([
  ['Price', 'Price 2'],
  ['Price 2', 'Price'],
])('AssignNames_%sThen%sAfterARemoval_GetDifferentNames', (first, second) => {
  // Arrange
  const removed = removeField(base, 'saved:price')
  const draft = addField(addField(removed, null, newDraftField(first)), null, newDraftField(second))

  // Act
  const names = assignNames(base, draft)

  // Assert
  const one = names.get(`new:${first}`)?.shown
  const other = names.get(`new:${second}`)?.shown
  expect([one, other].sort()).toEqual(['price2', 'price3'])
})

test('AssignNames_NameARelationshipHas_NumbersTheTopLevelOnly', () => {
  // Arrange
  const group = newDraftField('Group', { type: 'Object', fields: [newDraftField('Buyer id')] })
  const draft = addField(addField([], null, newDraftField('Customer id')), null, group)

  // Act
  const names = assignNames([], draft, [], ['customerId'])

  // Assert
  expect(names.get('new:Customer id')).toEqual({ shown: 'customerId2', sent: 'customerId2' })
  expect(levelNames([], draft, 'new:Group', undefined, [], ['customerId']).held.size).toBe(0)
})
