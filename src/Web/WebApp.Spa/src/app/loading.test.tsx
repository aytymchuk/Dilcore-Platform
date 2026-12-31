import { createMemoryRouter } from 'react-router'
import { afterEach, expect, test, vi } from 'vitest'
import { render } from 'vitest-browser-react'

import '@/shared/styles/global.css'
import { signedInFetch } from '@/shared/testing/session'

import { App } from './App'
import { createServices } from './createServices'
import { routes } from './routes'

const wakingUp = 'The server is waking up. This can take a minute.'

afterEach(() => void vi.useRealTimers())

const loader = () => document.querySelector('[data-slot="full-screen-loader"]')
const answer = (status: number) => Response.json({}, { status })

// Holds the answer to one request back until the test lets it go.
function held(matches: (path: string) => boolean, respond = signedInFetch) {
  let resolve = () => {}
  const promise = new Promise<void>((done) => void (resolve = done))
  const fetch: typeof globalThis.fetch = async (input, init) => {
    if (matches(String(input))) {
      await promise

      return respond(input, init)
    }

    return signedInFetch(input, init)
  }

  return { fetch, release: () => resolve() }
}

const noEntities = async () =>
  Response.json({ items: [], totalCount: 0, pageSize: 20, hasEntities: false })

function renderApp(path: string, fetch: typeof globalThis.fetch) {
  const router = createMemoryRouter(routes, { initialEntries: [path] })
  const getPath = () => router.state.location.pathname
  const services = createServices({ fetch, getPath })

  return { router, rendered: render(<App services={services} router={router} />) }
}

test('App_SlowProfileAfterTheSession_KeepsOneLoaderUntilThePageIsReady', async () => {
  // Arrange
  const session = held((path) => path === '/bff/session')
  const profile = held((path) => path === '/bff/profile')
  const screen = await renderApp('/', async (input, init) => {
    const first = String(input) === '/bff/session' ? session : profile

    return first.fetch(input, init)
  }).rendered
  await expect.poll(loader).not.toBeNull()
  const shown = loader()

  // Act
  session.release()
  await new Promise((resolve) => setTimeout(resolve, 100))

  // Assert
  expect(loader()).toBe(shown)
  profile.release()
  await expect.element(screen.getByRole('heading', { name: 'Select workspace' })).toBeVisible()
  await expect.poll(loader).toBeNull()
})

test('App_ApiWarmingUp_StaysOnTheLoaderThroughTheRetries', async () => {
  // Arrange
  let attempts = 0
  const fetch: typeof globalThis.fetch = async (input, init) => {
    const isWaking = String(input) === '/bff/profile' && ++attempts === 1

    return isWaking ? answer(503) : signedInFetch(input, init)
  }
  const screen = await renderApp('/', fetch).rendered

  // Act
  await expect.poll(loader).not.toBeNull()

  // Assert
  expect(screen.getByRole('alert').query()).toBeNull()
  await expect
    .element(screen.getByRole('heading', { name: 'Select workspace' }), { timeout: 5000 })
    .toBeVisible()
  expect(attempts).toBe(2)
})

test('App_SwitchingWorkspace_ShowsTheLoaderWithItsName', async () => {
  // Arrange
  const beta = held((path) => path === '/bff/workspaces/beta')
  const { router, rendered } = renderApp('/workspaces/acme', beta.fetch)
  const screen = await rendered
  await screen.getByRole('button', { name: 'Acme Corp, switch workspace' }).click()

  // Act
  await screen.getByRole('menuitem', { name: 'Beta Labs' }).click()

  // Assert
  await expect.poll(() => loader()?.textContent).toContain('Beta Labs')
  expect(screen.getByRole('heading', { name: 'Set up your workspace' }).query()).toBeNull()
  beta.release()
  await expect.element(screen.getByText(/^Beta Labs is empty\./)).toBeVisible()
  await expect.poll(loader).toBeNull()
  expect(router.state.location.pathname).toBe('/workspaces/beta')
})

test('App_SwitchingToAWorkspaceAsAMember_ShowsThatNothingIsSetUp', async () => {
  // Arrange
  const fetch: typeof globalThis.fetch = async (input, init) =>
    String(input) === '/bff/workspaces/beta/permissions'
      ? Response.json({ tenant: 'beta', permissions: [] })
      : signedInFetch(input, init)
  const screen = await renderApp('/workspaces/acme', fetch).rendered
  await screen.getByRole('button', { name: 'Acme Corp, switch workspace' }).click()

  // Act
  await screen.getByRole('menuitem', { name: 'Beta Labs' }).click()

  // Assert
  await expect.element(screen.getByRole('heading', { name: 'Nothing here yet' })).toBeVisible()
  await expect.element(screen.getByText(/^The owner of Beta Labs/)).toBeVisible()
})

test('App_PageInsideTheWorkspace_DoesNotUseTheLoader', async () => {
  // Arrange
  const fetch = vi.fn(signedInFetch)
  const { router, rendered } = renderApp('/workspaces/acme', fetch)
  const screen = await rendered
  await expect.element(screen.getByRole('heading', { name: 'Set up your workspace' })).toBeVisible()
  await expect.poll(loader).toBeNull()

  // Act
  await router.navigate('/workspaces/acme/elsewhere')

  // Assert
  await expect.element(screen.getByRole('heading', { name: 'Page not found' })).toBeVisible()
  expect(loader()).toBeNull()
})

test('App_OpeningAPageWhoseContentIsSlow_KeepsTheLoaderUntilItIsReady', async () => {
  // Arrange
  const entities = held((path) => path.startsWith('/bff/workspaces/acme/entities'), noEntities)

  // Act
  const screen = await renderApp('/workspaces/acme/admin/entities', entities.fetch).rendered
  await expect.poll(loader).not.toBeNull()
  await new Promise((resolve) => setTimeout(resolve, 600))

  // Assert
  expect(loader()?.textContent).toContain('Dilcore')
  entities.release()
  await expect.poll(loader).toBeNull()
  await expect
    .element(screen.getByRole('heading', { name: 'Nothing to keep track of yet' }))
    .toBeVisible()
})

test('App_SlowPageAfterTheAppHasOpened_ShowsPlaceholdersAndNotTheLoader', async () => {
  // Arrange
  const entities = held((path) => path.startsWith('/bff/workspaces/acme/entities'), noEntities)
  const { router, rendered } = renderApp('/workspaces/acme', entities.fetch)
  const screen = await rendered
  await expect.element(screen.getByRole('heading', { name: 'Set up your workspace' })).toBeVisible()
  await expect.poll(loader).toBeNull()

  // Act
  await router.navigate('/workspaces/acme/admin/entities')

  // Assert
  await expect.element(screen.getByRole('status', { name: 'Loading' })).toBeVisible()
  expect(loader()).toBeNull()
  entities.release()
})

test('App_OpeningAWorkspace_AsksForItOnce', async () => {
  // Arrange
  const fetch = vi.fn(signedInFetch)

  // Act
  const screen = await renderApp('/workspaces/acme', fetch).rendered
  await expect.element(screen.getByRole('heading', { name: 'Set up your workspace' })).toBeVisible()

  // Assert
  const asked = fetch.mock.calls.filter(([input]) => input === '/bff/workspaces/acme')
  expect(asked).toHaveLength(1)
})

test('App_WorkspaceFailsToLoad_ShowsInPlaceOfTheWholeScreenThatItDidNotOpen', async () => {
  // Arrange
  const fetch: typeof globalThis.fetch = async (input, init) =>
    String(input) === '/bff/workspaces/acme' ? answer(500) : signedInFetch(input, init)

  // Act
  const screen = await renderApp('/workspaces/acme', fetch).rendered

  // Assert
  await expect.element(screen.getByRole('button', { name: 'Try again' })).toBeVisible()
  await expect
    .element(screen.getByRole('heading', { name: 'This workspace did not open' }))
    .toBeVisible()
  expect(screen.getByRole('banner').query()).toBeNull()
  await expect.poll(loader).toBeNull()
})

test('App_SwitchingToAWorkspaceThatFails_NamesIt', async () => {
  // Arrange
  const fetch: typeof globalThis.fetch = async (input, init) => {
    const fails = String(input) === '/bff/workspaces/beta'

    return fails ? answer(500) : signedInFetch(input, init)
  }
  const screen = await renderApp('/workspaces/acme', fetch).rendered
  await screen.getByRole('button', { name: 'Acme Corp, switch workspace' }).click()

  // Act
  await screen.getByRole('menuitem', { name: 'Beta Labs' }).click()

  // Assert
  await expect
    .element(screen.getByRole('heading', { name: 'Beta Labs did not open' }))
    .toBeVisible()
})

test('App_WorkspaceRefused_KeepsTheTopBar', async () => {
  // Arrange
  const fetch: typeof globalThis.fetch = async (input, init) =>
    String(input) === '/bff/workspaces/acme' ? answer(403) : signedInFetch(input, init)

  // Act
  const screen = await renderApp('/workspaces/acme', fetch).rendered

  // Assert
  await expect.element(screen.getByRole('banner')).toBeVisible()
  await expect.poll(loader).toBeNull()
})

test('App_SessionFailsToLoad_ShowsTheErrorInPlaceOfTheLoader', async () => {
  // Act
  const screen = await renderApp('/', async () => answer(500)).rendered

  // Assert
  await expect.element(screen.getByRole('button', { name: 'Try again' })).toBeVisible()
  await expect.element(screen.getByRole('heading', { name: 'Dilcore did not open' })).toBeVisible()
  await expect.poll(loader).toBeNull()
  expect(screen.getByRole('banner').query()).toBeNull()
})

test('App_CancelOnASlowStart_OffersToTryAgain', async () => {
  // Arrange
  vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout', 'Date'] })
  const session = held((path) => path === '/bff/session')
  const screen = await renderApp('/', session.fetch).rendered
  await vi.advanceTimersByTimeAsync(4000)
  await expect.element(screen.getByText(wakingUp)).toBeVisible()

  // Act
  await screen.getByRole('button', { name: 'Cancel' }).click()

  // Assert
  await expect.element(screen.getByText('You cancelled this request.')).toBeVisible()
})
