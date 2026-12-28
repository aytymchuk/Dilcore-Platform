import { expect, test } from 'vitest'
import { render } from 'vitest-browser-react'

import { LoginFailedPage } from '.'

test('LoginFailedPage_WhenOpened_OffersToSignInAgain', async () => {
  // Act
  const screen = await render(<LoginFailedPage />)

  // Assert
  await expect.element(screen.getByRole('heading', { name: 'Sign-in did not work' })).toBeVisible()
  await expect
    .element(screen.getByRole('link', { name: 'Try again' }))
    .toHaveAttribute('href', '/bff/login')
})
