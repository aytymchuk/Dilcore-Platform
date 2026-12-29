import { createMemoryRouter } from 'react-router'
import { expect, test } from 'vitest'
import { page } from 'vitest/browser'
import { render } from 'vitest-browser-react'

import '@/shared/styles/global.css'
import { signedInFetch, tenantsBody } from '@/shared/testing/session'

import { App } from './App'
import { createServices } from './createServices'
import { routes } from './routes'

const acme = { ...tenantsBody[0], eTag: '1' }

// Keeps the name that was saved, for the workspace and for the list.
function server(permissions: string[]): typeof fetch {
  let stored = acme

  return async (input, init) => {
    const path = String(input)
    if (path === '/bff/workspaces/acme/permissions') {
      return Response.json({ tenant: 'acme', permissions })
    }

    if (path === '/bff/workspaces/acme') {
      stored = init?.method === 'PUT' ? { ...stored, ...JSON.parse(String(init.body)) } : stored

      return Response.json(stored)
    }

    return path === '/bff/workspaces' ? Response.json([stored]) : signedInFetch(input, init)
  }
}

async function renderApp(path: string, permissions: string[]) {
  const router = createMemoryRouter(routes, { initialEntries: [path] })
  const getPath = () => router.state.location.pathname
  const services = createServices({ fetch: server(permissions), getPath })
  await render(<App services={services} router={router} />)
}

const owner = ['workspace.admin.access', 'workspace.settings.update']
const switcher = (name: string) =>
  page.getByRole('banner').getByRole('button', { name: `${name}, switch workspace` })

test('GeneralSection_Saved_ShowsTheNewNameInTheTopBarAndTheList', async () => {
  // Arrange
  await page.viewport(1024, 700)
  await renderApp('/workspaces/acme/admin/general', owner)
  await page.getByLabelText('Workspace name').fill('Acme Kitchen')

  // Act
  await page.getByRole('button', { name: 'Save changes' }).click()

  // Assert
  await expect.element(switcher('Acme Kitchen')).toBeVisible()
  await switcher('Acme Kitchen').click()
  await expect.element(page.getByRole('menuitem', { name: /Acme Kitchen/ })).toBeVisible()
})

test('GeneralSection_Registered_IsListedUnderWorkspaceOnTheAdminHome', async () => {
  // Act
  await renderApp('/workspaces/acme/admin', owner)

  // Assert
  const group = page.getByRole('region', { name: 'Workspace' })
  await expect.element(group.getByText('Name, description and web address')).toBeVisible()
})

test('GeneralSection_WithoutTheSettingsPermission_IsRefused', async () => {
  // Act
  await renderApp('/workspaces/acme/admin/general', ['workspace.admin.access'])

  // Assert
  await expect.element(page.getByRole('heading', { name: 'Access denied' })).toBeVisible()
})
