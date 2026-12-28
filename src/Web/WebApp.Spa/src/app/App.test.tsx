import { createMemoryRouter, type RouteObject } from 'react-router'
import { expect, test, vi } from 'vitest'
import { render } from 'vitest-browser-react'
import { z } from 'zod'

import { useRequestQuery } from '@/shared/data/useRequest'
import { defineQuery } from '@/shared/mediator/requestType'
import { QueryState } from '@/shared/states/QueryState'
import { profileBody, sessionBody, signedInFetch } from '@/shared/testing/session'

import { App } from './App'
import { createServices } from './createServices'
import { MainLayout } from './layouts/MainLayout'
import { RouteError } from './RouteError'
import { routes } from './routes'

const signedIn = () => createServices({ fetch: signedInFetch })

function renderApp(path: string, appRoutes: RouteObject[] = routes, services = signedIn()) {
  const router = createMemoryRouter(appRoutes, { initialEntries: [path] })

  return { router, rendered: render(<App services={services} router={router} />) }
}

test('App_AtRoot_ShowsHomePageInMainLayout', async () => {
  // Act
  const screen = await renderApp('/').rendered

  // Assert
  await expect.element(screen.getByRole('heading', { name: 'Dilcore Platform' })).toBeVisible()
  await expect.element(screen.getByRole('banner')).toBeVisible()
  await expect.element(screen.getByRole('button', { name: /Switch to/ })).toBeVisible()
})

test('App_AtWorkspace_ShowsTenantInWorkspaceLayout', async () => {
  // Act
  const screen = await renderApp('/workspaces/acme').rendered

  // Assert
  await expect.element(screen.getByRole('banner').getByText('acme')).toBeVisible()
  await expect.element(screen.getByRole('heading', { name: 'Workspace' })).toBeVisible()
})

test.each(['/missing', '/workspaces/acme/missing'])(
  'App_UnknownPath%s_ShowsNotFoundWithWayHome',
  async (path) => {
    // Arrange
    const { router, rendered } = renderApp(path)
    const screen = await rendered
    await expect.element(screen.getByRole('heading', { name: 'Page not found' })).toBeVisible()

    // Act
    await screen.getByRole('link', { name: 'Go to home' }).click()

    // Assert
    await expect.poll(() => router.state.location.pathname).toBe('/')
  },
)

test('App_PageThrows_ShowsErrorAndRecoversOnRetry', async () => {
  // Arrange
  const errorLog = vi.spyOn(console, 'error').mockImplementation(() => {})
  let broken = true
  function Page() {
    if (broken) {
      throw new Error('boom')
    }

    return <p>Recovered</p>
  }
  const appRoutes = [{ path: '/', Component: Page, ErrorBoundary: RouteError }]
  const screen = await renderApp('/', appRoutes).rendered
  await expect.element(screen.getByRole('alert')).toBeVisible()
  broken = false

  // Act
  await screen.getByRole('button', { name: 'Try again' }).click()

  // Assert
  await expect.element(screen.getByText('Recovered')).toBeVisible()
  errorLog.mockRestore()
})

test('App_SignedOut_StartsLogin', async () => {
  // Arrange
  const login = { start: vi.fn(() => true) }
  const services = createServices({ login, fetch: async () => new Response(null, { status: 401 }) })

  // Act
  const screen = await renderApp('/', routes, services).rendered

  // Assert
  await expect.poll(() => login.start.mock.calls.length).toBe(1)
  await expect.element(screen.getByRole('status')).toBeVisible()
})

test('App_ApiAnswers401_StartsLoginThroughTheMediator', async () => {
  // Arrange
  const me = defineQuery<void, string>('test/me')
  function Profile() {
    const query = useRequestQuery(me, undefined)

    return <QueryState query={query}>{(name) => <p>{name}</p>}</QueryState>
  }
  const login = { start: vi.fn(() => true) }
  const notifier = { error: vi.fn(), success: vi.fn() }
  const services = createServices({
    login,
    notifier,
    fetch: async () => new Response(null, { status: 401 }),
    features: [(mediator, { api }) => mediator.register(me, () => api.get('/me', z.string()))],
  })
  const appRoutes = [{ Component: MainLayout, children: [{ index: true, Component: Profile }] }]

  // Act
  await renderApp('/', appRoutes, services).rendered

  // Assert
  await expect.poll(() => login.start.mock.calls.length).toBe(1)
  expect(notifier.error).not.toHaveBeenCalled()
})

test('App_AtLoginFailed_ShowsRetryWithoutAskingForASession', async () => {
  // Arrange
  const fetch = vi.fn()

  // Act
  const screen = await renderApp('/login-failed', routes, createServices({ fetch })).rendered

  // Assert
  await expect.element(screen.getByRole('link', { name: 'Try again' })).toBeVisible()
  expect(fetch).not.toHaveBeenCalled()
})

test('App_UnregisteredUser_RegistersAndArrivesHome', async () => {
  // Arrange
  let registered = false
  const fetch: typeof globalThis.fetch = async (input) => {
    const path = String(input)
    if (path === '/bff/session') {
      return Response.json(sessionBody)
    }

    registered ||= path === '/api/users/register'

    return registered
      ? Response.json(profileBody)
      : Response.json({ errorCode: 'NOT_FOUND' }, { status: 404 })
  }
  const { router, rendered } = renderApp('/', routes, createServices({ fetch }))
  const screen = await rendered
  await expect.element(screen.getByLabelText('First name')).toHaveValue('Ada')
  expect(router.state.location.pathname).toBe('/register')

  // Act
  await screen.getByRole('button', { name: 'Complete registration' }).click()

  // Assert
  await expect.element(screen.getByRole('heading', { name: 'Dilcore Platform' })).toBeVisible()
  await expect.element(screen.getByRole('button', { name: 'User menu' })).toBeVisible()
  expect(router.state.location.pathname).toBe('/')
})
