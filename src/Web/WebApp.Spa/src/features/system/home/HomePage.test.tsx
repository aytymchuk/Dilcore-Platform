import { expect, test } from 'vitest'
import { render } from 'vitest-browser-react'

import { HomePage } from '.'

test('HomePage_WhenOpened_ShowsThatReactRunsBehindTheBff', async () => {
  const screen = await render(<HomePage />)

  await expect.element(screen.getByText(/running behind the BFF/)).toBeVisible()
})
