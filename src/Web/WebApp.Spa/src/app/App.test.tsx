import { expect, test } from 'vitest'
import { render } from 'vitest-browser-react'

import { App } from './App'

test('App_WhenOpened_ShowsHomePage', async () => {
  const screen = await render(<App />)

  await expect.element(screen.getByRole('heading', { name: 'Dilcore Platform' })).toBeVisible()
})
