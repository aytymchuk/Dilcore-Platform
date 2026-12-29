import { createMemoryRouter } from 'react-router'
import { expect, test } from 'vitest'
import { page } from 'vitest/browser'
import { render } from 'vitest-browser-react'

import '@/shared/styles/global.css'
import { signedInFetch } from '@/shared/testing/session'

import { App } from '../App'
import { createServices } from '../createServices'
import { routes } from '../routes'

test('WorkspaceLayout_LongTenantNameOnNarrowScreen_CutsItToOneLine', async () => {
  // Arrange
  const tenant = 'a-very-long-tenant-name-'.repeat(3)
  await page.viewport(360, 640)
  const router = createMemoryRouter(routes, { initialEntries: [`/workspaces/${tenant}`] })

  // Act
  const screen = await render(
    <App services={createServices({ fetch: signedInFetch })} router={router} />,
  )

  // Assert
  const name = screen.getByRole('banner').getByText(tenant)
  await expect.element(name).toBeVisible()
  const header = screen.getByRole('banner').element().getBoundingClientRect()
  expect(name.element().getBoundingClientRect().height).toBeLessThan(header.height / 2)
  expect(name.element().scrollWidth).toBeGreaterThan(name.element().clientWidth)
  expect(name.element().getAttribute('title')).toBe(tenant)
  const account = screen.getByRole('button', { name: 'User menu' }).element()
  expect(account.getBoundingClientRect().right).toBeLessThanOrEqual(360)
})
