import { expect, test } from 'vitest'

import { renderWithServices, testServices } from '@/shared/testing/services'
import { ThemeProvider } from '@/shared/theme/ThemeProvider'

import { UserMenu } from '.'

function renderMenu(name: string, services = testServices()) {
  return renderWithServices(
    <ThemeProvider>
      <UserMenu name={name} email="ada@example.com" />
    </ThemeProvider>,
    services,
  )
}

test('UserMenu_Opened_ShowsNameEmailAndSignOut', async () => {
  // Arrange
  const screen = await renderMenu('Ada Lovelace')
  const trigger = screen.getByRole('button', { name: 'User menu' })
  await expect.element(trigger).toHaveTextContent('A')

  // Act
  await trigger.click()

  // Assert
  await expect.element(screen.getByText('Ada Lovelace')).toBeVisible()
  await expect.element(screen.getByText('ada@example.com')).toBeVisible()
  await expect
    .element(screen.getByRole('menuitem', { name: 'Sign out' }))
    .toHaveAttribute('href', '/bff/logout')
})

test('UserMenu_NameWithLeadingSpace_StillShowsTheInitial', async () => {
  // Act
  const screen = await renderMenu(' ada Lovelace')

  // Assert
  await expect.element(screen.getByRole('button', { name: 'User menu' })).toHaveTextContent('A')
  expect(screen.getByRole('button', { name: 'User menu' }).element().textContent).toBe('A')
})

test('UserMenu_ThemeItem_SwitchesAndSavesTheTheme', async () => {
  // Arrange
  const services = testServices()
  const screen = await renderMenu('Ada Lovelace', services)
  await screen.getByRole('button', { name: 'User menu' }).click()

  // Act
  await screen.getByRole('menuitem', { name: 'Switch to dark theme' }).click()

  // Assert
  await expect.poll(() => services.themeStore.load()).toBe('dark')
  await screen.getByRole('button', { name: 'User menu' }).click()
  await expect
    .element(screen.getByRole('menuitem', { name: 'Switch to light theme' }))
    .toBeVisible()
})
