import { expect, test } from 'vitest'

import {
  freeName,
  isSameName,
  isTakenName,
  listOf,
  sideTitles,
  suggestedNames,
} from './relationshipNames'

test.each([
  ['Billing customer', ' billing CUSTOMER ', true],
  ['Billing customer', 'Billing customers', false],
])('IsSameName_%sAnd%s_IgnoresCaseAndSpacesAround', (first, second, isSame) => {
  // Act & Assert
  expect(isSameName(first, second)).toBe(isSame)
})

test.each([
  [[] as string[], 'Customer'],
  [['customer'], 'Customer 2'],
  [['Customer', 'Customer 2'], 'Customer 3'],
])('FreeName_Taken%s_IsNumberedUntilFree', (taken, name) => {
  // Act & Assert
  expect(freeName('Customer', taken)).toBe(name)
})

test('FreeName_LongAndTaken_StaysWithinTheLimit', () => {
  // Arrange
  const long = 'x'.repeat(128)

  // Act
  const name = freeName(long, [long])

  // Assert
  expect(name).toBe(`${'x'.repeat(126)} 2`)
})

const pair = { entity: 'Order', other: 'Customer', isSelf: false }
const none = { own: [], reverse: [], isConnected: false }

test.each([
  ['ManyToOne', 'Customer', 'Orders'],
  ['OneToMany', 'Customers', 'Order'],
  ['OneToOne', 'Customer', 'Order'],
] as const)('SuggestedNames_%s_ArePluralWhereASideSeesMany', (type, name, reverseName) => {
  // Act & Assert
  expect(suggestedNames({ ...pair, type }, none)).toEqual({ name, reverseName })
})

test('SuggestedNames_AlreadyConnected_LeavesThisSideEmptyAndNumbersTheOther', () => {
  // Arrange
  const taken = { own: ['Customer'], reverse: ['orders'], isConnected: true }

  // Act
  const names = suggestedNames({ ...pair, type: 'ManyToOne' }, taken)

  // Assert
  expect(names).toEqual({ name: '', reverseName: 'Orders 2' })
})

test('SuggestedNames_ToItself_SuggestsNothing', () => {
  // Act
  const names = suggestedNames({ ...pair, isSelf: true, type: 'ManyToOne' }, none)

  // Assert
  expect(names).toEqual({ name: '', reverseName: '' })
})

test.each([
  ['ManyToOne', 'What do you call the one person?', 'What do you call the many people?'],
  ['OneToMany', 'What do you call the many people?', 'What do you call the one person?'],
  ['OneToOne', 'What do you call the first person?', 'What do you call the other person?'],
] as const)('SideTitles_%sToItself_AsksWhoIsWho', (type, first, second) => {
  // Act
  const titles = sideTitles({ entity: 'Person', other: 'Person', isSelf: true, type })

  // Assert
  expect(titles).toEqual([first, second])
})

test('SideTitles_AnotherEntity_SaysWhereEachNameShows', () => {
  // Act
  const titles = sideTitles({ ...pair, type: 'ManyToOne' })

  // Assert
  expect(titles).toEqual(['On Order it is called', 'On Customer it is called'])
})

test.each([
  [['A'], 'A'],
  [['A', 'B'], 'A and B'],
  [['A', 'B', 'C'], 'A, B and C'],
])('ListOf_%s_IsJoinedWithAnd', (names, text) => {
  // Act & Assert
  expect(listOf(names)).toBe(text)
})

test('IsTakenName_NothingTypedYet_IsNotTaken', () => {
  // Act & Assert
  expect(isTakenName(' ', [''])).toBe(false)
})
