import { expect, test } from 'vitest'
import { page, userEvent } from 'vitest/browser'

import '@/shared/styles/global.css'
import { renderSlice, tenantBody } from '@/shared/testing/tenancy'

import { registerTenantList, TenantSwitcher } from '.'

const tenants = [tenantBody('Acme Corp', 'acme-corp'), tenantBody('Beta Labs', 'beta-labs')]
const listed = () => Response.json(tenants)

async function openSwitcher(respond: () => Response | Promise<Response>, label = 'Acme Corp') {
  const rendered = await renderSlice(
    <TenantSwitcher tenant="acme-corp" label={label} />,
    registerTenantList,
    respond,
  )
  await rendered.screen.getByRole('button', { name: /switch workspace/ }).click()

  return rendered
}

test('TenantSwitcher_Opened_ListsWorkspacesAndMarksTheCurrentOne', async () => {
  // Act
  const { screen } = await openSwitcher(listed)

  // Assert
  const current = screen.getByRole('menuitem', { name: 'Acme Corp' })
  await expect.element(current).toHaveAttribute('aria-current', 'page')
  const other = screen.getByRole('menuitem', { name: 'Beta Labs' })
  await expect.element(other).toHaveAttribute('href', '/workspaces/beta-labs')
  await expect.element(other).not.toHaveAttribute('aria-current')
  await expect
    .element(screen.getByRole('menuitem', { name: 'All workspaces' }))
    .toHaveAttribute('href', '/')
})

test('TenantSwitcher_Closed_AsksForNothing', async () => {
  // Act
  const { fetch } = await renderSlice(
    <TenantSwitcher tenant="acme-corp" label="Acme Corp" />,
    registerTenantList,
    listed,
  )

  // Assert
  expect(fetch).not.toHaveBeenCalled()
})

test('TenantSwitcher_WhileLoading_StillOffersAllWorkspaces', async () => {
  // Act
  const { screen } = await openSwitcher(() => new Promise<Response>(() => {}))

  // Assert
  await expect.element(screen.getByText('Loading workspaces…')).toBeVisible()
  await expect.element(screen.getByRole('menuitem', { name: 'All workspaces' })).toBeVisible()
})

test('TenantSwitcher_Failure_LoadsAgainOnRetry', async () => {
  // Arrange
  let calls = 0
  const { screen } = await openSwitcher(() =>
    ++calls === 1 ? Response.json({}, { status: 500 }) : listed(),
  )

  // Act
  await screen.getByRole('menuitem', { name: 'Try again' }).click()

  // Assert
  await expect.element(screen.getByRole('menuitem', { name: 'Beta Labs' })).toBeVisible()
})

test('TenantSwitcher_LongName_IsCutToOneLineWithTheNameOnHover', async () => {
  // Arrange
  await page.viewport(360, 640)
  const label = 'A very long workspace name '.repeat(4).trim()

  // Act
  const { screen } = await renderSlice(
    <div className="flex w-64">
      <TenantSwitcher tenant="acme-corp" label={label} />
    </div>,
    registerTenantList,
    listed,
  )

  // Assert
  const name = screen.getByText(label)
  await expect.element(name).toHaveAttribute('title', label)
  expect(name.element().scrollWidth).toBeGreaterThan(name.element().clientWidth)
})

test('TenantSwitcher_Refused_SaysAccessDeniedWithoutRetry', async () => {
  // Act
  const { screen } = await openSwitcher(() => Response.json({}, { status: 403 }))

  // Assert
  await expect.element(screen.getByRole('alert')).toHaveTextContent('Access denied')
  expect(screen.getByRole('menuitem', { name: 'Try again' }).query()).toBeNull()
  await expect.element(screen.getByRole('menuitem', { name: 'All workspaces' })).toBeVisible()
})

test('TenantSwitcher_RefusedAfterLoading_DropsTheList', async () => {
  // Arrange
  let calls = 0
  const { screen } = await openSwitcher(() =>
    ++calls === 1 ? listed() : Response.json({}, { status: 403 }),
  )
  await expect.element(screen.getByRole('menuitem', { name: 'Beta Labs' })).toBeVisible()
  await userEvent.keyboard('{Escape}')

  // Act
  await screen.getByRole('button', { name: /switch workspace/ }).click()

  // Assert
  await expect.element(screen.getByRole('alert')).toHaveTextContent('Access denied')
  expect(screen.getByRole('menuitem', { name: 'Beta Labs' }).query()).toBeNull()
})
