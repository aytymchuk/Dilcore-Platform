import { expect, test } from 'vitest'

import { fakeSystemTheme, renderWithServices, testServices } from '@/shared/testing/services'

import { ThemeProvider } from './ThemeProvider'
import { useTheme } from './themeContext'

function ThemeToggle() {
  const { theme, toggle } = useTheme()

  return <button onClick={toggle}>Switch to {theme === 'dark' ? 'light' : 'dark'} theme</button>
}

const isDark = () => document.documentElement.classList.contains('dark')

function renderToggle(services = testServices()) {
  return renderWithServices(
    <ThemeProvider>
      <ThemeToggle />
    </ThemeProvider>,
    services,
  )
}

test('Theme_NothingSaved_FollowsSystemChanges', async () => {
  // Arrange
  const systemTheme = fakeSystemTheme('dark')
  const screen = await renderToggle(testServices({ systemTheme }))
  expect(isDark()).toBe(true)

  // Act
  systemTheme.change('light')

  // Assert
  await expect.element(screen.getByRole('button', { name: 'Switch to dark theme' })).toBeVisible()
  expect(isDark()).toBe(false)
})

test('Toggle_Clicked_SavesAndAppliesOtherTheme', async () => {
  // Arrange
  const services = testServices()
  const screen = await renderToggle(services)

  // Act
  await screen.getByRole('button', { name: 'Switch to dark theme' }).click()

  // Assert
  await expect.element(screen.getByRole('button', { name: 'Switch to light theme' })).toBeVisible()
  expect(isDark()).toBe(true)
  expect(services.themeStore.load()).toBe('dark')
})

test('Theme_Saved_WinsOverSystem', async () => {
  // Arrange
  const themeStore = { load: () => 'light' as const, save: () => {} }
  const systemTheme = fakeSystemTheme('dark')

  // Act
  await renderToggle(testServices({ themeStore, systemTheme }))

  // Assert
  expect(isDark()).toBe(false)
})
