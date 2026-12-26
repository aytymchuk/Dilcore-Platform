import { expect, test } from 'vitest'

import { createThemeStore } from './themeStore'

function memoryStorage(initial: Record<string, string> = {}) {
  const values = new Map(Object.entries(initial))

  return {
    getItem: (key: string) => values.get(key) ?? null,
    setItem: (key: string, value: string) => void values.set(key, value),
  }
}

function blockedStorage(): never {
  throw new Error('Storage is blocked.')
}

test('Load_AfterSave_ReturnsSavedTheme', () => {
  // Arrange
  const storage = memoryStorage()
  createThemeStore(() => storage).save('dark')

  // Act
  const loaded = createThemeStore(() => storage).load()

  // Assert
  expect(loaded).toBe('dark')
})

test.each([
  ['NothingSaved', {}],
  ['UnknownValue', { 'dilcore.theme': 'purple' }],
])('Load_%s_ReturnsUndefined', (_, initial) => {
  // Arrange
  const storage = memoryStorage(initial as Record<string, string>)

  // Act & Assert
  expect(createThemeStore(() => storage).load()).toBeUndefined()
})

test('LoadAndSave_BlockedStorage_DoNotThrow', () => {
  // Arrange
  const store = createThemeStore(blockedStorage)

  // Act & Assert
  expect(() => store.save('light')).not.toThrow()
  expect(store.load()).toBeUndefined()
})
