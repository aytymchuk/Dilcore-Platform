import { createMemoryRouter, type RouteObject } from 'react-router'
import { expect, test, vi } from 'vitest'
import { render } from 'vitest-browser-react'
import { z } from 'zod'

import { useRequestQuery } from '@/shared/data/useRequest'
import type { Services } from '@/shared/di/services'
import { defineQuery } from '@/shared/mediator/requestType'
import { QueryState } from '@/shared/states/QueryState'
import { profileBody, sessionBody, signedInFetch, tenantsBody } from '@/shared/testing/session'

import { App } from './App'
import { createServices } from './createServices'
import { MainLayout } from './layouts/MainLayout'
import { RouteError } from './RouteError'
import { routes } from './routes'

// The memory router leaves the address bar alone, so the tenant is read from the router.
function renderApp(path: string, appRoutes: RouteObject[] = routes, services?: Services) {
  const router = createMemoryRouter(appRoutes, { initialEntries: [path] })
  const getPath = () => router.state.location.pathname
  const app = services ?? createServices({ fetch: signedInFetch, getPath })

  return { router, rendered: render(<App services={app} router={router} />) }
}

test('App_AtRoot_ShowsHomePageInMainLayout', async () => {
  // Act
  const screen = await renderApp('/').rendered

  // Assert
  await expect.element(screen.getByRole('heading', { name: 'Select workspace' })).toBeVisible()
  await expect.element(screen.getByRole('banner')).toBeVisible()
  await expect.element(screen.getByRole('button', { name: 'User menu' })).toBeVisible()
})

test('App_AtWorkspace_ShowsTheDisplayNameInTheHeaderAndOnThePage', async () => {
  // Act
  const screen = await renderApp('/workspaces/acme').rendered

  // Assert
  await expect.element(screen.getByRole('heading', { name: 'Acme Corp' })).toBeVisible()
  await expect.element(screen.getByRole('banner').getByText('Acme Corp')).toBeVisible()
  await expect.element(screen.getByText('Rockets and anvils.')).toBeVisible()
})

test('App_AtUnknownWorkspace_SaysSoOnceAndKeepsTheSwitcher', async () => {
  // Arrange
  const { router, rendered } = renderApp('/workspaces/nobody/missing')
  const screen = await rendered
  const heading = screen.getByRole('heading', { name: 'Workspace not available' })
  await expect.element(heading).toBeVisible()
  expect(screen.getByRole('main').getByRole('link').query()).toBeNull()
  expect(screen.getByText('There is nothing at this address.').query()).toBeNull()

  // Act
  await screen.getByRole('button', { name: 'nobody, switch workspace' }).click()
  await screen.getByRole('menuitem', { name: 'Beta Labs' }).click()

  // Assert
  await expect.poll(() => router.state.location.pathname).toBe('/workspaces/beta')
})

test('App_AtRefusedWorkspace_MarksItsPermissionsForReload', async () => {
  // Arrange
  const fetch: typeof globalThis.fetch = async (input, init) =>
    String(input) === '/bff/workspaces/acme'
      ? Response.json({ errorCode: 'FORBIDDEN' }, { status: 403 })
      : signedInFetch(input, init)
  const services = createServices({ fetch, getPath: () => '/workspaces/acme' })
  const permissions = ['identity/getPermissions', 'acme', 'acme']
  services.queryClient.setQueryData(permissions, ['workspace.admin.access'])

  // Act
  await renderApp('/workspaces/acme', routes, services).rendered

  // Assert
  await expect.poll(() => services.queryClient.getQueryState(permissions)?.isInvalidated).toBe(true)
})

// A refusal that says nothing about the workspace, so the page shows it.
const refusingFetch: typeof fetch = async (input, init) =>
  String(input) === '/bff/workspaces/acme'
    ? Response.json({ errorCode: 'OTHER' }, { status: 403 })
    : signedInFetch(input, init)

test('App_RefusedPage_SaysSoInPlaceWithTheTopBar', async () => {
  // Arrange
  const services = createServices({ fetch: refusingFetch, getPath: () => '/workspaces/acme' })

  // Act
  const { router, rendered } = renderApp('/workspaces/acme', routes, services)
  const screen = await rendered

  // Assert
  const main = screen.getByRole('main')
  await expect.element(main.getByRole('heading', { name: 'Access denied' })).toBeVisible()
  await expect.element(screen.getByRole('banner')).toBeVisible()
  expect(router.state.location.pathname).toBe('/workspaces/acme')
})

test('App_CardOnTheHomePage_OpensItsWorkspace', async () => {
  // Arrange
  const { router, rendered } = renderApp('/')
  const screen = await rendered

  // Act
  await screen.getByRole('link', { name: /Acme Corp/ }).click()

  // Assert
  await expect.element(screen.getByRole('heading', { name: 'Acme Corp' })).toBeVisible()
  expect(router.state.location.pathname).toBe('/workspaces/acme')
})

test.each([
  ['Beta Labs', '/workspaces/beta', 'Beta Labs'],
  ['All workspaces', '/', 'Select workspace'],
])('App_Switcher%s_GoesThere', async (item, path, heading) => {
  // Arrange
  const { router, rendered } = renderApp('/workspaces/acme')
  const screen = await rendered
  await screen.getByRole('button', { name: 'Acme Corp, switch workspace' }).click()

  // Act
  await screen.getByRole('menuitem', { name: item }).click()

  // Assert
  await expect.element(screen.getByRole('heading', { name: heading })).toBeVisible()
  expect(router.state.location.pathname).toBe(path)
})

test('App_WorkspaceCreated_ShowsItInTheList', async () => {
  // Arrange
  const tenants = [...tenantsBody]
  const fetch: typeof globalThis.fetch = async (input, init) => {
    const isList = String(input) === '/bff/workspaces'
    if (isList && init?.method === 'POST') {
      tenants.push({ name: 'Gamma', systemName: 'gamma', description: null })

      return Response.json(tenants.at(-1), { status: 201 })
    }

    return isList ? Response.json(tenants) : signedInFetch(input, init)
  }
  const screen = await renderApp('/', routes, createServices({ fetch })).rendered
  await screen.getByRole('button', { name: 'Create workspace' }).click()
  await screen.getByLabelText('Name').fill('Gamma')

  // Act
  await screen.getByRole('dialog').getByRole('button', { name: 'Create workspace' }).click()

  // Assert
  await expect.element(screen.getByRole('link', { name: /Gamma/ })).toBeVisible()
})

// A server without workspaces until one is created.
function firstWorkspaceFetch(): typeof globalThis.fetch {
  const tenants: { name: string; systemName: string; description: null }[] = []

  return async (input, init) => {
    const path = String(input)
    const gamma = { name: 'Gamma', systemName: 'gamma', description: null }
    if (path === '/bff/workspaces/gamma') {
      return Response.json(gamma)
    }

    if (path === '/bff/workspaces' && init?.method === 'POST') {
      tenants.push(gamma)

      return Response.json(gamma, { status: 201 })
    }

    return path === '/bff/workspaces' ? Response.json(tenants) : signedInFetch(input, init)
  }
}

test('App_FirstWorkspaceCreated_OpensItAndShowsTheListAfterwards', async () => {
  // Arrange
  const fetch = firstWorkspaceFetch()
  const { router, rendered } = renderApp('/', routes, createServices({ fetch }))
  const screen = await rendered
  await screen.getByLabelText('Name').fill('Gamma')

  // Act
  await screen.getByRole('button', { name: 'Create workspace' }).click()

  // Assert
  await expect.poll(() => router.state.location.pathname).toBe('/workspaces/gamma')
  await expect.element(screen.getByText('Workspace created')).toBeVisible()
  await router.navigate('/')
  await expect.element(screen.getByRole('link', { name: /Gamma/ })).toBeVisible()
  expect(screen.getByRole('heading', { name: 'Create your first workspace' }).query()).toBeNull()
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
  await expect.element(screen.getByText('Loading', { exact: true })).toBeInTheDocument()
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
    features: [(mediator, { bff }) => mediator.register(me, () => bff.get('/me', z.string()))],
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
  const fetch: typeof globalThis.fetch = async (input, init) => {
    const path = String(input)
    if (path === '/bff/session') {
      return Response.json(sessionBody)
    }

    if (path === '/bff/workspaces') {
      return Response.json(tenantsBody)
    }

    registered ||= path === '/bff/profile' && init?.method === 'POST'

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
  await expect.element(screen.getByRole('heading', { name: 'Select workspace' })).toBeVisible()
  await expect.element(screen.getByRole('button', { name: 'User menu' })).toBeVisible()
  expect(router.state.location.pathname).toBe('/')
})
