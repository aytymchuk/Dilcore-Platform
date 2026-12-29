import { expect, test } from 'vitest'

import { createMenuStore } from './menuStore'

function memoryStorage() {
  const values = new Map<string, string>()

  return {
    getItem: (key: string) => values.get(key) ?? null,
    setItem: (key: string, value: string) => void values.set(key, value),
  }
}

test('createMenuStore_NothingSaved_IsExpanded', () => {
  // Arrange
  const store = createMenuStore(() => memoryStorage())

  // Act & Assert
  expect(store.isCollapsed('ada')).toBe(false)
})

test('createMenuStore_Saved_IsRememberedPerUser', () => {
  // Arrange
  const storage = memoryStorage()

  // Act
  createMenuStore(() => storage).setCollapsed('ada', true)

  // Assert
  expect(createMenuStore(() => storage).isCollapsed('ada')).toBe(true)
  expect(createMenuStore(() => storage).isCollapsed('grace')).toBe(false)
})

test('createMenuStore_BlockedStorage_StaysExpandedWithoutFailing', () => {
  // Arrange
  const store = createMenuStore(() => {
    throw new Error('blocked')
  })

  // Act
  store.setCollapsed('ada', true)

  // Assert
  expect(store.isCollapsed('ada')).toBe(false)
})
