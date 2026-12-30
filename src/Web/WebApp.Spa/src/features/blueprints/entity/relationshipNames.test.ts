import { expect, test } from 'vitest'

import {
  betweenName,
  freeName,
  isSameName,
  isTakenName,
  listOf,
  manyExplanation,
  manyNames,
  manyTitles,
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

const products = { entity: 'Order', other: 'Product', isSelf: false }
const nothingTaken = { own: [], reverse: [], isConnected: false }

test('ManyNames_AnotherEntity_SuggestsAllFour', () => {
  // Act
  const names = manyNames(products, nothingTaken)

  // Assert
  expect(names).toEqual({
    ownSide: 'Products',
    first: 'Order',
    second: 'Product',
    otherSide: 'Orders',
  })
})

test('ManyNames_ToItself_SuggestsNone', () => {
  // Act
  const names = manyNames({ entity: 'Product', other: 'Product', isSelf: true }, nothingTaken)

  // Assert
  expect(names).toEqual({ ownSide: '', first: '', second: '', otherSide: '' })
})

test('ManyNames_TakenNames_AreNumbered', () => {
  // Act
  const names = manyNames(products, { own: ['products'], reverse: ['Orders'], isConnected: false })

  // Assert
  expect(names).toMatchObject({ ownSide: 'Products 2', otherSide: 'Orders 2' })
})

test('ManyNames_AlreadyConnected_LeavesTheOwnSideToBeNamed', () => {
  // Act
  const names = manyNames(products, { ...nothingTaken, isConnected: true })

  // Assert
  expect(names).toMatchObject({ ownSide: '', otherSide: 'Orders' })
})

test('ManyNames_EntitiesOfTheSameName_NumbersTheSecondSide', () => {
  // Act
  const names = manyNames({ entity: 'Order', other: 'Order', isSelf: false }, nothingTaken)

  // Assert
  expect(names).toMatchObject({ first: 'Order', second: 'Order 2' })
})

test.each([
  [false, [], 'Order product'],
  [false, ['order PRODUCT'], 'Order product 2'],
  [true, [], 'Product link'],
])('BetweenName_ToItself%s_With%j_Is%s', (isSelf, taken, name) => {
  // Act
  const entity = isSelf ? 'Product' : 'Order'

  // Assert
  expect(betweenName({ entity, other: 'Product', isSelf }, taken)).toBe(name)
})

test('ManyTitles_AnotherEntity_SaysWhereEachNameShows', () => {
  // Act
  const titles = manyTitles(products, 'Order product')

  // Assert
  expect(titles).toEqual([
    'On Order it is called',
    'On Order product, the order is called',
    'On Order product, the product is called',
    'On Product it is called',
  ])
})

test('ManyTitles_ToItself_TellsTheSidesApart', () => {
  // Act
  const titles = manyTitles({ entity: 'Product', other: 'Product', isSelf: true }, 'Product link')

  // Assert
  expect(titles).toEqual([
    'On Product, the products it has are called',
    'On Product link, the first product is called',
    'On Product link, the other product is called',
    'On Product, the products that have it are called',
  ])
})

test.each([
  [
    false,
    'An order can have many products and a product can be in many orders, so something has to hold each pair.',
    'Each order product belongs to one order and one product.',
  ],
  [
    true,
    'A product can have many other products and can be listed by many other products, so something has to hold each pair.',
    'Each product link belongs to one product and one other product.',
  ],
])('ManyExplanation_ToItself%s_SaysWhyAndWhatWillExist', (isSelf, why, after) => {
  // Act
  const [entity, between] = isSelf ? ['Product', 'Product link'] : ['Order', 'Order product']
  const explanation = manyExplanation({ entity, other: 'Product', isSelf }, between)

  // Assert
  expect(explanation).toEqual({ why, after })
})

test.each([
  ['', false],
  ['  ', true],
])('ManyExplanation_NoNameYet"%s"_StillReads', (between, isSelf) => {
  // Act
  const { after } = manyExplanation({ entity: 'Order', other: 'Order', isSelf }, between)

  // Assert
  expect(after).toMatch(/^Each of its records belongs to one order and one/)
})
