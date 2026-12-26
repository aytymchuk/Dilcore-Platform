import { expect, test } from 'vitest'
import { render } from 'vitest-browser-react'

import { App } from './App'

test('App_WhenOpened_ShowsHomePage', async () => {
  // Act
  const screen = await render(<App />)

  // Assert
  await expect.element(screen.getByRole('heading', { name: 'Dilcore Platform' })).toBeVisible()
})
