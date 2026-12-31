import { createMemoryRouter } from 'react-router'
import { beforeEach, expect, test } from 'vitest'
import { page } from 'vitest/browser'
import { render } from 'vitest-browser-react'

import '@/shared/styles/global.css'
import { signedInFetch } from '@/shared/testing/session'

import { App } from './App'
import { createServices } from './createServices'
import { routes } from './routes'

const permissionsPath = '/bff/workspaces/acme/permissions'
const setUpText = 'Acme Corp is empty. Start with what your team needs to keep track of.'
const nothingText = 'The owner of Acme Corp has not set up any pages. Check back later.'

function withPermissions(answer: () => Response | Promise<Response>): typeof fetch {
  return async (input, init) =>
    String(input) === permissionsPath ? answer() : signedInFetch(input, init)
}

const granting = (permissions: string[]) => Response.json({ tenant: 'acme', permissions })
const owner = withPermissions(() => granting(['workspace.admin.access']))
const member = withPermissions(() => granting([]))

async function renderApp(fetch: typeof globalThis.fetch) {
  const router = createMemoryRouter(routes, { initialEntries: ['/workspaces/acme'] })
  const getPath = () => router.state.location.pathname
  const services = createServices({ fetch, getPath })
  await render(<App services={services} router={router} />)

  return router
}

const main = () => page.getByRole('main')
const heading = (name: string) => page.getByRole('heading', { name, exact: true })
const startSetup = () => main().getByRole('link', { name: 'Start setup' })

beforeEach(async () => {
  window.localStorage.clear()
  await page.viewport(1024, 700)
})

test('AppHome_WithAdminAccess_OffersToStartTheSetup', async () => {
  // Act
  await renderApp(owner)

  // Assert
  await expect.element(heading('Set up your workspace')).toBeVisible()
  await expect.element(main().getByText(setUpText)).toBeVisible()
  await expect.element(startSetup()).toBeVisible()
  expect(main().getByText('Rockets and anvils.').query()).toBeNull()
  expect(heading('Nothing here yet').query()).toBeNull()
})

test('AppHome_StartSetup_OpensTheAdminHome', async () => {
  // Arrange
  const router = await renderApp(owner)

  // Act
  await startSetup().click()

  // Assert
  await expect.element(heading('Manage Acme Corp')).toBeVisible()
  expect(router.state.location.pathname).toBe('/workspaces/acme/admin')
})

test('AppHome_WithoutAdminAccess_SaysNothingIsSetUpAndHasNoButton', async () => {
  // Act
  await renderApp(member)

  // Assert
  await expect.element(heading('Nothing here yet')).toBeVisible()
  await expect.element(main().getByText(nothingText)).toBeVisible()
  expect(main().getByRole('link').query()).toBeNull()
  expect(main().getByRole('button').query()).toBeNull()
  expect(heading('Set up your workspace').query()).toBeNull()
})

const longName = 'A'.repeat(100)

function withLongName(fetch: typeof globalThis.fetch): typeof globalThis.fetch {
  return async (input, init) =>
    String(input) === '/bff/workspaces/acme'
      ? Response.json({ name: longName, systemName: 'acme' })
      : fetch(input, init)
}

test.each([
  ['WithAdminAccess', owner],
  ['WithoutAdminAccess', member],
])('AppHome_LongName%s_WrapsOnAPhone', async (_, fetch) => {
  // Arrange
  await page.viewport(390, 780)

  // Act
  await renderApp(withLongName(fetch))

  // Assert
  await expect.element(main().getByText(new RegExp(longName))).toBeVisible()
  const content = main().element()
  expect(content.scrollWidth).toBe(content.clientWidth)
})

test('AppHome_PermissionsOnTheirWay_ShowsNeitherText', async () => {
  // Arrange
  let answer: (response: Response) => void = () => {}
  const held = new Promise<Response>((resolve) => void (answer = resolve))

  // Act
  await renderApp(withPermissions(() => held))

  // Assert
  await expect.poll(() => document.querySelector('[data-slot="full-screen-loader"]')).not.toBeNull()
  expect(main().getByRole('heading').query()).toBeNull()
  answer(granting([]))
  await expect.element(heading('Nothing here yet')).toBeVisible()
})

test('AppHome_PermissionsFail_OffersRetry', async () => {
  // Arrange
  let isBroken = true
  const fetch = withPermissions(() =>
    isBroken ? Response.json({}, { status: 500 }) : granting([]),
  )
  await renderApp(fetch)
  const retry = main().getByRole('button', { name: 'Try again' })
  await expect.element(retry).toBeVisible()
  expect(heading('Nothing here yet').query()).toBeNull()
  isBroken = false

  // Act
  await retry.click()

  // Assert
  await expect.element(heading('Nothing here yet')).toBeVisible()
})
