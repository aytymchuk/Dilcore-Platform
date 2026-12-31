import { expect, test } from 'vitest'

import { addressOf, noFilters, readAddress } from './pageSearch'

const read = (search: string) => readAddress(new URLSearchParams(search))

test('readAddress_SearchAndFilters_AreReadWithThePage', () => {
  // Act
  const address = read('?page=3&search=a%26b&tag=sales&tag=stock&baseOnly=true')

  // Assert
  expect(address).toEqual({ page: 3, search: 'a&b', tags: ['sales', 'stock'], baseOnly: true })
})

test.each(['', '?page=two&search=%20&tag=&baseOnly=no'])(
  'readAddress_%s_IsTheFirstPageOfEverything',
  (search) => {
    // Act
    const address = read(search)

    // Assert
    expect(address).toEqual({ page: 1, ...noFilters })
  },
)

test('addressOf_WrittenAndReadAgain_IsTheSame', () => {
  // Arrange
  const address = { page: 2, search: 'a & b', tags: ['sales'], baseOnly: true }

  // Act
  const written = addressOf(address)

  // Assert
  expect(written).toBe('?page=2&search=a+%26+b&tag=sales&baseOnly=true')
  expect(read(written)).toEqual(address)
})

test('addressOf_NoFilters_HasOnlyThePage', () => {
  // Act
  const written = addressOf({ page: 1, ...noFilters })

  // Assert
  expect(written).toBe('?page=1')
})
