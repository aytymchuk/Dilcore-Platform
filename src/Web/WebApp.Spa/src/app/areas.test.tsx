import { createMemoryRouter } from 'react-router'
import { beforeEach, expect, test, vi } from 'vitest'
import { page } from 'vitest/browser'
import { render } from 'vitest-browser-react'

import '@/shared/styles/global.css'
import { profileBody, signedInFetch } from '@/shared/testing/session'

import { AdminError } from './AdminError'
import { App } from './App'
import { createServices } from './createServices'
import { routes } from './routes'

const ownerPermissions = ['workspace.admin.access']
const permissionsPath = '/bff/workspaces/acme/permissions'

function withPermissions(answer: () => Response | Promise<Response>): typeof fetch {
  return async (input, init) =>
    String(input) === permissionsPath ? answer() : signedInFetch(input, init)
}

const answering = (permissions: string[]) =>
  withPermissions(() => Response.json({ tenant: 'acme', permissions }))

const owner = answering(ownerPermissions)
const member = answering([])

async function renderApp(path: string, fetch: typeof globalThis.fetch = owner) {
  const router = createMemoryRouter(routes, { initialEntries: [path] })
  const getPath = () => router.state.location.pathname
  const services = createServices({ fetch, getPath })
  const screen = await render(<App services={services} router={router} />)

  return { screen, router }
}

const link = (name: string) => page.getByRole('link', { name, exact: true })
const heading = (name: string) => page.getByRole('heading', { name, exact: true })
const banner = () => page.getByRole('banner')
const menu = (name: 'App' | 'Admin') => page.getByRole('navigation', { name, exact: true })
const adminMark = () => banner().getByText('Admin', { exact: true })

beforeEach(async () => {
  window.localStorage.clear()
  await page.viewport(1024, 700)
})

test('Areas_WorkspaceAddress_OpensAppWithTheTopBarAndItsMenu', async () => {
  // Act
  await renderApp('/workspaces/acme')

  // Assert
  await expect.element(heading('Acme Corp')).toBeVisible()
  await expect.element(page.getByText('Rockets and anvils.')).toBeVisible()
  await expect.element(menu('App').getByRole('link', { name: 'Home' })).toBeVisible()
  await expect.element(link('Manage workspace')).toBeVisible()
  await expect.element(banner().getByRole('button', { name: 'User menu' })).toBeVisible()
  await expect
    .element(banner().getByRole('button', { name: 'Acme Corp, switch workspace' }))
    .toBeVisible()
  expect(adminMark().query()).toBeNull()
  expect(link('Back to app').query()).toBeNull()
})

test('Areas_ManageWorkspace_OpensAdminAndBackAndForwardWork', async () => {
  // Arrange
  const { router } = await renderApp('/workspaces/acme')

  // Act
  await link('Manage workspace').click()

  // Assert
  await expect.element(heading('Manage Acme Corp')).toBeVisible()
  await expect.element(adminMark()).toBeVisible()
  await expect.element(menu('Admin').getByRole('link', { name: 'Home' })).toBeVisible()
  await expect.element(link('Back to app')).toBeVisible()
  await router.navigate(-1)
  await expect.element(heading('Acme Corp')).toBeVisible()
  await router.navigate(1)
  await expect.element(heading('Manage Acme Corp')).toBeVisible()
  await link('Back to app').click()
  await expect.element(heading('Acme Corp')).toBeVisible()
  expect(router.state.location.pathname).toBe('/workspaces/acme')
})

test('Areas_AdminAddressLoadedAfresh_OpensAdmin', async () => {
  // Act
  await renderApp('/workspaces/acme/admin')

  // Assert
  await expect.element(heading('Manage Acme Corp')).toBeVisible()
  await expect.element(menu('Admin')).toBeVisible()
})

test('Areas_WithoutPermission_HasNoSwitch', async () => {
  // Arrange
  let isAnswered = false
  const fetch = withPermissions(() => {
    isAnswered = true

    return Response.json({ tenant: 'acme', permissions: [] })
  })

  // Act
  await renderApp('/workspaces/acme', fetch)

  // Assert
  await expect.element(heading('Acme Corp')).toBeVisible()
  await expect.poll(() => isAnswered).toBe(true)
  expect(link('Manage workspace').query()).toBeNull()
})

test.each(['/workspaces/acme/admin', '/workspaces/acme/admin/general'])(
  'Areas_%sWithoutPermission_ShowsAccessDeniedWithTheTopBarAndMenu',
  async (path) => {
    // Act
    const { router } = await renderApp(path, member)

    // Assert
    const main = page.getByRole('main')
    await expect.element(main.getByRole('heading', { name: 'Access denied' })).toBeVisible()
    await expect.element(menu('App').getByRole('link', { name: 'Home' })).toBeVisible()
    await expect.element(banner().getByRole('button', { name: 'User menu' })).toBeVisible()
    expect(link('Back to app').query()).toBeNull()
    expect(link('Manage workspace').query()).toBeNull()
    expect(adminMark().query()).toBeNull()
    expect(router.state.location.pathname).toBe(path)
  },
)

test('Areas_AdminWhilePermissionsLoad_ShowsPlaceholdersInTheContent', async () => {
  // Arrange
  const fetch = withPermissions(() => new Promise<Response>(() => {}))

  // Act
  await renderApp('/workspaces/acme/admin', fetch)

  // Assert
  await expect.element(page.getByRole('main').getByRole('status')).toBeInTheDocument()
  await expect.element(menu('Admin')).toBeVisible()
  expect(heading('Access denied').query()).toBeNull()
})

test('Areas_PermissionsFail_OffersRetryInAdmin', async () => {
  // Arrange
  let calls = 0
  const fetch = withPermissions(() =>
    ++calls === 1
      ? Response.json({}, { status: 500 })
      : Response.json({ tenant: 'acme', permissions: ownerPermissions }),
  )
  await renderApp('/workspaces/acme/admin', fetch)

  // Act
  await page.getByRole('button', { name: 'Try again' }).click()

  // Assert
  await expect.element(heading('Manage Acme Corp')).toBeVisible()
})

test.each([
  ['App', '/workspaces/acme/missing'],
  ['Admin', '/workspaces/acme/admin/missing'],
] as const)('Areas_UnknownAddressIn%s_ShowsNotFoundBesideItsMenu', async (area, path) => {
  // Act
  await renderApp(path)

  // Assert
  await expect.element(heading('Page not found')).toBeVisible()
  await expect.element(menu(area)).toBeVisible()
})

test('Areas_UnavailableWorkspace_HasNoMenuAndNoSwitch', async () => {
  // Act
  await renderApp('/workspaces/nobody/admin')

  // Assert
  await expect.element(heading('Workspace not available')).toBeVisible()
  expect(page.getByRole('navigation', { name: /^(App|Admin)$/ }).query()).toBeNull()
  expect(link('Manage workspace').query()).toBeNull()
  expect(link('Back to app').query()).toBeNull()
})

test('Areas_CollapsedMenu_StaysCollapsedInTheOtherArea', async () => {
  // Arrange
  await renderApp('/workspaces/acme')
  await page.getByRole('button', { name: 'Collapse menu' }).click()

  // Act
  await link('Manage workspace').click()

  // Assert
  await expect.element(page.getByRole('button', { name: 'Expand menu' })).toBeVisible()
  expect(window.localStorage.getItem(`dilcore.menu.${profileBody.id}`)).toBe('collapsed')
})

test('Areas_Phone_KeepsTheSwitchAndTheAccountButtonAndShowsABottomBar', async () => {
  // Arrange
  await page.viewport(390, 700)

  // Act
  await renderApp('/workspaces/acme')

  // Assert
  await expect.element(link('Manage workspace').getByText('workspace')).not.toBeVisible()
  await expect.element(banner().getByRole('button', { name: 'User menu' })).toBeVisible()
  await expect.element(menu('App').getByRole('link', { name: 'Home' })).toBeVisible()
  expect(page.getByRole('button', { name: 'Collapse menu' }).query()).toBeNull()
  await link('Manage workspace').click()
  await expect.element(link('Back to app')).toBeVisible()
  await expect.element(adminMark()).toBeVisible()
})

test('Areas_AdminPageBreaks_ReloadsOnRetry', async () => {
  // Arrange
  const errorLog = vi.spyOn(console, 'error').mockImplementation(() => {})
  const reloadPage = vi.fn()
  const appRoutes = [
    {
      path: '/',
      ErrorBoundary: AdminError,
      Component: () => {
        throw new Error('The code did not arrive.')
      },
    },
  ]
  const router = createMemoryRouter(appRoutes)
  const services = createServices({ fetch: owner, reloadPage })
  const screen = await render(<App services={services} router={router} />)

  // Act
  await screen.getByRole('button', { name: 'Try again' }).click()

  // Assert
  expect(reloadPage).toHaveBeenCalledOnce()
  errorLog.mockRestore()
})

test('Areas_PhoneInAdmin_ShowsAShortWorkspaceNameWhole', async () => {
  // Arrange
  await page.viewport(390, 700)

  // Act
  await renderApp('/workspaces/acme/admin')

  // Assert
  await expect.element(adminMark()).toBeVisible()
  const name = banner().getByText('Acme Corp').element()
  expect(name.scrollWidth).toBeLessThanOrEqual(name.clientWidth)
})
