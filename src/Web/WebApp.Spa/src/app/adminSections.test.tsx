import { Box, KeyRound, Users } from 'lucide-react'
import { lazy } from 'react'
import { createMemoryRouter, Route, Routes } from 'react-router'
import { beforeEach, expect, test } from 'vitest'
import { page } from 'vitest/browser'
import { render } from 'vitest-browser-react'

import '@/shared/styles/global.css'
import { signedInFetch } from '@/shared/testing/session'

import type { AdminSection } from './adminSection'
import { App } from './App'
import { createServices } from './createServices'
import { routes } from './routes'

function UsersPage() {
  return (
    <Routes>
      <Route index element={<h1>All users</h1>} />
      <Route path=":id" element={<h1>One user</h1>} />
    </Routes>
  )
}

const users: AdminSection = {
  group: 'People',
  label: 'Users',
  description: 'Who can use this workspace',
  icon: Users,
  path: 'users',
  permission: 'users.manage',
  // Loaded when opened, as a real section is.
  Page: lazy(async () => ({ default: UsersPage })),
  SetupStep: () => <p>Invite your team.</p>,
}

const general: AdminSection = {
  group: 'Workspace',
  label: 'General',
  description: 'Name and description',
  icon: Box,
  path: 'general',
  permission: 'settings.update',
  Page: () => <h1>General settings</h1>,
}

const roles: AdminSection = {
  ...general,
  group: 'People',
  label: 'Roles',
  path: 'roles',
  icon: KeyRound,
}

const everything = ['workspace.admin.access', 'users.manage', 'settings.update']

function granting(permissions: string[]): typeof fetch {
  return async (input, init) =>
    String(input) === '/bff/workspaces/acme/permissions'
      ? Response.json({ tenant: 'acme', permissions })
      : signedInFetch(input, init)
}

type Options = { sections?: AdminSection[]; permissions?: string[] }

async function renderAdmin(below = '', options: Options = {}) {
  const { sections = [general, users], permissions = everything } = options
  const path = `/workspaces/acme/admin${below}`
  const router = createMemoryRouter(routes, { initialEntries: [path] })
  const getPath = () => router.state.location.pathname
  const services = createServices({ fetch: granting(permissions), getPath })
  await render(<App services={services} router={router} adminSections={sections} />)

  return router
}

const main = () => page.getByRole('main')
const menu = () => page.getByRole('navigation', { name: 'Admin', exact: true })
const menuLink = (name: string) => menu().getByRole('link', { name, exact: true })
const heading = (name: string) => page.getByRole('heading', { name, exact: true })
const homeGroup = (name: string) => main().getByRole('region', { name, exact: true })
const groupHeadings = () =>
  [...main().element().querySelectorAll('h2')].map((found) => found.textContent)

beforeEach(async () => {
  window.localStorage.clear()
  await page.viewport(1024, 700)
})

test('AdminSections_Registered_ShowInTheMenuAfterHomeInGroupOrder', async () => {
  // Act
  await renderAdmin()

  // Assert
  await expect.element(menuLink('Users')).toBeVisible()
  const names = [...menu().element().querySelectorAll('a')].map((link) => link.textContent)
  expect(names).toEqual(['Home', 'Users', 'General'])
  await expect.element(menu().getByRole('group', { name: 'People' })).toBeVisible()
  await expect.element(menu().getByRole('group', { name: 'Workspace' })).toBeVisible()
})

test('AdminSections_Registered_AreListedOnAdminHomeWithSetupSteps', async () => {
  // Act
  await renderAdmin()

  // Assert
  await expect.element(heading('Manage Acme Corp')).toBeVisible()
  await expect.element(homeGroup('People').getByText('Who can use this workspace')).toBeVisible()
  await expect.element(homeGroup('Workspace').getByText('Name and description')).toBeVisible()
  await expect.element(main().getByText('Invite your team.')).toBeVisible()
  expect(groupHeadings()).toEqual(['People', 'Workspace'])
})

test('AdminSections_OpenOnAdminHome_ShowsThePageAndMarksItInTheMenu', async () => {
  // Arrange
  const router = await renderAdmin()

  // Act
  await main().getByRole('link', { name: 'Open Users' }).click()

  // Assert
  await expect.element(heading('All users')).toBeVisible()
  await expect.element(menuLink('Users')).toHaveAttribute('aria-current', 'page')
  expect(router.state.location.pathname).toBe('/workspaces/acme/admin/users')
})

test('AdminSections_AddressBelowASection_ShowsItsPageAndKeepsItCurrent', async () => {
  // Act
  await renderAdmin('/users/42')

  // Assert
  await expect.element(heading('One user')).toBeVisible()
  await expect.element(menuLink('Users')).toHaveAttribute('aria-current', 'page')
})

test('AdminSections_WithoutItsPermission_IsNotListedAndHidesItsEmptyGroup', async () => {
  // Act
  await renderAdmin('', { permissions: ['workspace.admin.access', 'settings.update'] })

  // Assert
  await expect.element(menuLink('General')).toBeVisible()
  expect(menuLink('Users').query()).toBeNull()
  expect(menu().getByRole('group', { name: 'People' }).query()).toBeNull()
  expect(main().getByText('Invite your team.').query()).toBeNull()
  expect(groupHeadings()).toEqual(['Workspace'])
})

test.each(['/users', '/users/42'])(
  'AdminSections_%sWithoutItsPermission_ShowsAccessDeniedInTheContent',
  async (below) => {
    // Act
    const router = await renderAdmin(below, { permissions: ['workspace.admin.access'] })

    // Assert
    await expect.element(main().getByRole('heading', { name: 'Access denied' })).toBeVisible()
    await expect.element(menuLink('Home')).toBeVisible()
    expect(router.state.location.pathname).toBe(`/workspaces/acme/admin${below}`)
  },
)

test('AdminSections_NoneRegistered_ShowsOnlyTheIntroOnAdminHome', async () => {
  // Act
  await renderAdmin('', { sections: [] })

  // Assert
  await expect.element(heading('Manage Acme Corp')).toBeVisible()
  expect(groupHeadings()).toEqual([])
  expect(menu().element().querySelectorAll('a')).toHaveLength(1)
})

test('AdminSections_Phone_AreReachedFromTheBottomBarAndMore', async () => {
  // Arrange
  await page.viewport(390, 700)
  const sections = [users, roles, general]
  await renderAdmin('', { sections })

  // Act
  await menu().getByRole('button', { name: 'More' }).click()
  await page.getByRole('dialog').getByRole('link', { name: 'General', exact: true }).click()

  // Assert
  await expect.element(heading('General settings')).toBeVisible()
})

test('AdminSections_CollapsedMenu_ShowsEachSectionAsAnIcon', async () => {
  // Arrange
  await renderAdmin()
  await page.getByRole('button', { name: 'Collapse menu' }).click()

  // Act
  await menuLink('General').click()

  // Assert
  await expect.element(heading('General settings')).toBeVisible()
})
