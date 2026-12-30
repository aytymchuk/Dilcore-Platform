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
  connects: [],
  baseOnly: false,
  baseFor: [],
}

const order = {
  id: '2',
  eTag: '1',
  schemaName: 'order',
  name: 'Order',
  tags: [],
  baseOnly: false,
  fieldCount: 0,
  fields: [],
  relationships: [],
  connects: [],
  bases: [],
  basesIncomplete: false,
  derived: [],
}

function answerEntity(path: string, method?: string) {
  if (method === 'POST' || method === 'DELETE') {
    return Response.json({ id: '2' })
  }

  return path.endsWith('/entities/2') ? Response.json(order) : undefined
}

function server(permissions: string[], items = [customer]): typeof fetch {
  return async (input, init) => {
    const path = String(input)
    if (path === '/bff/workspaces/acme/permissions') {
      return Response.json({ tenant: 'acme', permissions })
    }

    const one = answerEntity(path, init?.method)
    if (one) {
      return one
    }

    if (path === '/bff/workspaces/acme/entity-tags') {
      return Response.json({ tags: [] })
    }

    const hasEntities = items.length > 0

    return path.startsWith('/bff/workspaces/acme/entities')
      ? Response.json({ items, totalCount: items.length, pageSize: 20, hasEntities })
      : signedInFetch(input, init)
  }
}

async function renderApp(path: string, permissions: string[], items = [customer]) {
  const router = createMemoryRouter(routes, { initialEntries: [path] })
  const getPath = () => router.state.location.pathname
  const services = createServices({ fetch: server(permissions, items), getPath })
  await render(<App services={services} router={router} />)

  return router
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

function middleOf(element: Element) {
  const { left, right, top, bottom } = element.getBoundingClientRect()
  return { x: (left + right) / 2, y: (top + bottom) / 2 }
}

test('EntitiesSection_NoEntities_PutsTheFirstStepInTheMiddleOfThePage', async () => {
  // Arrange
  await page.viewport(1600, 900)
  const title = page.getByRole('heading', { name: 'Nothing to keep track of yet' })

  // Act
  await renderApp('/workspaces/acme/admin/entities', viewer, [])

  // Assert
  await expect.element(title).toBeVisible()
  const firstStep = middleOf(title.element().closest('[data-first-step]')!)
  const content = middleOf(page.getByRole('main').element())
  expect(firstStep.x).toBeCloseTo(content.x, 0)
  expect(firstStep.y).toBeCloseTo(content.y, 0)
})

const manager = [...viewer, 'workspace.blueprints.manage']

test('EntitiesSection_FirstEntityCreated_OpensItsOwnPage', async () => {
  // Arrange
  const router = await renderApp('/workspaces/acme/admin/entities', manager, [])
  await page.getByRole('button', { name: 'Create entity' }).click()
  await page.getByRole('textbox', { name: 'Name', exact: true }).fill('Order')

  // Act
  await page.getByRole('dialog').getByRole('button', { name: 'Create entity' }).click()

  // Assert
  await expect.element(page.getByRole('heading', { name: 'Add the first field' })).toBeVisible()
  expect(router.state.location.pathname).toBe('/workspaces/acme/admin/entities/2/fields')
})

test('EntitiesSection_EntityDeleted_OpensTheList', async () => {
  // Arrange
  const router = await renderApp('/workspaces/acme/admin/entities/2/settings', manager)
  await page.getByRole('button', { name: 'Delete Order' }).click()
  await page.getByRole('checkbox', { name: 'I understand that this cannot be undone' }).click()

  // Act
  await page.getByRole('dialog').getByRole('button', { name: 'Delete Order' }).click()

  // Assert
  await expect.element(page.getByRole('heading', { name: 'Entities' })).toBeVisible()
  expect(router.state.location.pathname).toBe('/workspaces/acme/admin/entities')
})

test('EntitiesSection_UnknownAddressBelowAnEntity_IsNotFound', async () => {
  // Act
  await renderApp('/workspaces/acme/admin/entities/2/fields/more', manager)

  // Assert
  await expect.element(page.getByRole('heading', { name: 'Page not found' })).toBeVisible()
})

test('EntitiesSection_NameOfARow_OpensTheEntity', async () => {
  // Arrange
  const router = await renderApp('/workspaces/acme/admin/entities', viewer)

  // Act
  await page.getByRole('link', { name: 'Customer' }).click()

  // Assert
  await expect
    .poll(() => router.state.location.pathname)
    .toBe('/workspaces/acme/admin/entities/1/fields')
})
