import { expect, test } from 'vitest'
import { render } from 'vitest-browser-react'

import { UserMenu } from '.'

test('UserMenu_Opened_ShowsNameEmailAndSignOut', async () => {
  // Arrange
  const screen = await render(<UserMenu name="Ada Lovelace" email="ada@example.com" />)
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
  const screen = await render(<UserMenu name=" ada Lovelace" email="ada@example.com" />)

  // Assert
  await expect.element(screen.getByRole('button', { name: 'User menu' })).toHaveTextContent('A')
  expect(screen.getByRole('button', { name: 'User menu' }).element().textContent).toBe('A')
})
