import { expect, test } from 'vitest'
import { render } from 'vitest-browser-react'

import { HomePage } from '.'

test('HomePage_WhenOpened_ShowsThatReactRunsBehindTheBff', async () => {
  // Act
  const screen = await render(<HomePage />)

  // Assert
  await expect.element(screen.getByText(/running behind the BFF/)).toBeVisible()
})
