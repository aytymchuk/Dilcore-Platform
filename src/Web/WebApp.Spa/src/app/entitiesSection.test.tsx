import { createMemoryRouter } from 'react-router'
import { beforeEach, expect, test } from 'vitest'
import { page } from 'vitest/browser'
import { render } from 'vitest-browser-react'

import '@/shared/styles/global.css'
import { signedInFetch } from '@/shared/testing/session'

import { App } from './App'
import { createServices } from './createServices'
import { routes } from './routes'

const customer = {
  id: '1',
  schemaName: 'customer',
  name: 'Customer',
  tags: [],
  fieldCount: 2,
  connectsTo: [],
  baseOnly: false,
}

function server(permissions: string[]): typeof fetch {
  return async (input, init) => {
    const path = String(input)
    if (path === '/bff/workspaces/acme/permissions') {
      return Response.json({ tenant: 'acme', permissions })
    }

    return path.startsWith('/bff/workspaces/acme/entities')
      ? Response.json({ items: [customer], totalCount: 1, pageSize: 20 })
      : signedInFetch(input, init)
  }
}

async function renderApp(path: string, permissions: string[]) {
  const router = createMemoryRouter(routes, { initialEntries: [path] })
  const getPath = () => router.state.location.pathname
  const services = createServices({ fetch: server(permissions), getPath })
  await render(<App services={services} router={router} />)
}

const viewer = ['workspace.admin.access']
const note = () => page.getByText('You can look around here.', { exact: false })

beforeEach(async () => {
  window.localStorage.clear()
  await page.viewport(1024, 700)
})

test('EntitiesSection_Registered_IsUnderDataSetupAndOpensTheList', async () => {
  // Arrange
  await renderApp('/workspaces/acme/admin', viewer)
  const group = page.getByRole('region', { name: 'Data setup' })

  // Act
  await group.getByRole('link', { name: 'Open Entities' }).click()

  // Assert
  await expect.element(page.getByRole('heading', { name: 'Entities' })).toBeVisible()
  await expect.element(page.getByRole('listitem').getByText('Customer').first()).toBeVisible()
})

test('EntitiesSection_WithoutTheBlueprintsPermission_ShowsTheListAsViewOnly', async () => {
  // Act
  await renderApp('/workspaces/acme/admin/entities', viewer)

  // Assert
  await expect.element(note()).toBeVisible()
})

test('EntitiesSection_WithTheBlueprintsPermission_HasNoViewOnlyNote', async () => {
  // Act
  await renderApp('/workspaces/acme/admin/entities', [...viewer, 'workspace.blueprints.manage'])

  // Assert
  await expect.element(page.getByRole('heading', { name: 'Entities' })).toBeVisible()
  expect(note().query()).toBeNull()
})
