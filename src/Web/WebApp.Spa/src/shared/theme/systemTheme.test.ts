import { expect, test, vi } from 'vitest'

import { createSystemTheme } from './systemTheme'

function fakeQuery(matches: boolean) {
  return { matches, addEventListener: vi.fn(), removeEventListener: vi.fn() }
}

test.each([
  [true, 'dark'],
  [false, 'light'],
])('Current_PrefersDark%s_ReturnsTheme', (matches, theme) => {
  // Arrange
  const system = createSystemTheme(() => fakeQuery(matches))

  // Act & Assert
  expect(system.current()).toBe(theme)
})

test('Subscribe_ThenUnsubscribe_AddsAndRemovesListener', () => {
  // Arrange
  const query = fakeQuery(false)
  const listener = vi.fn()

  // Act
  createSystemTheme(() => query).subscribe(listener)()

  // Assert
  expect(query.addEventListener).toHaveBeenCalledWith('change', listener)
  expect(query.removeEventListener).toHaveBeenCalledWith('change', listener)
})
