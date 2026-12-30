import { expect, test } from 'vitest'

import {
  bothSentences,
  choiceTexts,
  lowerName,
  pluralName,
  rulesFor,
  sentenceOf,
  textOf,
  withArticle,
} from './relationshipSentences'

const texts = (type: Parameters<typeof bothSentences>[0], isSelf = false) =>
  bothSentences(type, 'Order', isSelf ? 'Order' : 'Customer', isSelf).map(textOf)

test.each([
  ['ManyToOne', 'Each order belongs to one customer', 'Each customer can have many orders'],
  ['OneToMany', 'Each order can have many customers', 'Each customer belongs to one order'],
  ['OneToOne', 'Each order has one customer', 'Each customer has one order'],
] as const)('BothSentences_%s_ReadFromBothEnds', (type, forward, reverse) => {
  // Act
  const sentences = texts(type)

  // Assert
  expect(sentences).toEqual([forward, reverse])
})

test.each([
  ['ManyToOne', 'belongs to one other order', 'can have many other orders'],
  ['OneToMany', 'can have many other orders', 'belongs to one other order'],
  ['OneToOne', 'has one other order', 'has one other order'],
] as const)('BothSentences_%sToItself_SaysOther', (type, forward, reverse) => {
  // Act
  const sentences = texts(type, true)

  // Assert
  expect(sentences).toEqual([`Each order ${forward}`, `Each order ${reverse}`])
})

test('SentenceOf_Any_KeepsTheOtherEntityApartForALink', () => {
  // Act
  const sentence = sentenceOf('OneToMany', 'Order', 'Person', false)

  // Assert
  expect(sentence).toEqual({ lead: 'Each order can have many', noun: 'people' })
})

test.each([
  [false, ['ManyToOne', 'OneToMany', 'OneToOne', 'ManyToMany']],
  [true, ['ManyToOne', 'OneToOne', 'ManyToMany']],
])('RulesFor_Self%s_LeavesOutTheSameRuleReadBackwards', (isSelf, rules) => {
  // Act & Assert
  expect(rulesFor(isSelf)).toEqual(rules)
})

test.each([
  ['Order product', 'order product'],
  ['VAT code', 'VAT code'],
  ['iPhone', 'iPhone'],
])('LowerName_%s_KeepsWordsWithFurtherCapitals', (name, lower) => {
  // Act & Assert
  expect(lowerName(name)).toBe(lower)
})

test.each([
  ['Customer', 'Customers'],
  ['Person', 'People'],
  ['Order company', 'Order companies'],
  ['VAT code', 'VAT codes'],
  ['Company VAT', 'Company VATs'],
])('PluralName_%s_ChangesTheLastWord', (name, plural) => {
  // Act & Assert
  expect(pluralName(name)).toBe(plural)
})

test.each([
  ['order', 'an order'],
  ['customer', 'a customer'],
  ['invoice', 'an invoice'],
  ['update', 'an update'],
  ['uninvited guest', 'an uninvited guest'],
  ['user', 'a user'],
  ['usage', 'a usage'],
  ['unit', 'a unit'],
  ['unique code', 'a unique code'],
  ['university', 'a university'],
])('WithArticle_%s_PutsTheRightOneBefore', (word, text) => {
  // Act & Assert
  expect(withArticle(word)).toBe(text)
})

test.each([
  [
    false,
    'Each order can have many products, and the other way round',
    'Each product can be in many orders',
  ],
  [
    true,
    'Each product can have many other products, and the other way round',
    'Each product can be listed by many other products',
  ],
])('ChoiceTexts_ManyToManyToItself%s_SaysBothEnds', (isSelf, forward, reverse) => {
  // Act
  const texts = isSelf
    ? choiceTexts('ManyToMany', 'Product', 'Product', true)
    : choiceTexts('ManyToMany', 'Order', 'Product', false)

  // Assert
  expect(texts).toEqual([forward, reverse])
})

test('ChoiceTexts_OneOfTheTypes_SaysTheTwoSentences', () => {
  // Act
  const texts = choiceTexts('ManyToOne', 'Order', 'Customer', false)

  // Assert
  expect(texts).toEqual([
    'Each order belongs to one customer',
    'Each customer can have many orders',
  ])
})
