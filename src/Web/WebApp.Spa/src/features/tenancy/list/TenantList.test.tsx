import { expect, test } from 'vitest'
import { page } from 'vitest/browser'

import '@/shared/styles/global.css'
import { renderSlice, tenantBody } from '@/shared/testing/tenancy'

import { registerTenantList, TenantList } from '.'

const tenants = [
  tenantBody('Acme Corp', 'acme-corp', 'Rockets and anvils.'),
  tenantBody('Beta Labs', 'beta-labs'),
  tenantBody('A very long workspace name '.repeat(4), 'long-name', 'Long text. '.repeat(45)),
  tenantBody('x'.repeat(100), 'one-word', 'y'.repeat(500)),
]

function renderList(respond: () => Response | Promise<Response>) {
  return renderSlice(
    <TenantList
      header={<h1>Select workspace</h1>}
      createCard={<button>Add workspace</button>}
      firstStep={<button>Create the first one</button>}
    />,
    registerTenantList,
    respond,
  )
}

test('TenantList_WithTenants_LinksEachCardToItsWorkspace', async () => {
  // Act
  const { screen, fetch } = await renderList(() => Response.json(tenants.slice(0, 2)))

  // Assert
  const acme = screen.getByRole('link', { name: /Acme Corp/ })
  await expect.element(acme).toHaveAttribute('href', '/workspaces/acme-corp')
  await expect.element(acme.getByText('Rockets and anvils.')).toBeVisible()
  await expect.element(screen.getByRole('link', { name: /Beta Labs/ })).toBeVisible()
  await expect.element(screen.getByRole('button', { name: 'Add workspace' })).toBeVisible()
  await expect.element(screen.getByRole('heading', { name: 'Select workspace' })).toBeVisible()
  expect(screen.getByRole('button', { name: 'Create the first one' }).query()).toBeNull()
  expect(screen.getByText(/projects|members|Owner/).query()).toBeNull()
  expect(fetch).toHaveBeenCalledWith('/bff/workspaces', expect.anything())
})

test('TenantList_NoTenants_ShowsTheFirstStepInPlaceOfThePage', async () => {
  // Act
  const { screen } = await renderList(() => Response.json([]))

  // Assert
  await expect.element(screen.getByRole('button', { name: 'Create the first one' })).toBeVisible()
  expect(screen.getByRole('heading', { name: 'Select workspace' }).query()).toBeNull()
  expect(screen.getByRole('button', { name: 'Add workspace' }).query()).toBeNull()
  expect(screen.getByRole('list').query()).toBeNull()
})

test('TenantList_WhileLoading_SaysSo', async () => {
  // Act
  const { screen } = await renderList(() => new Promise<Response>(() => {}))

  // Assert
  await expect.element(screen.getByText('Loading', { exact: true })).toBeInTheDocument()
})

test('TenantList_Failure_ShowsTheErrorAndLoadsAgainOnRetry', async () => {
  // Arrange
  let calls = 0
  const { screen, notifier } = await renderList(() =>
    ++calls === 1
      ? Response.json({ traceId: 'abc' }, { status: 500 })
      : Response.json(tenants.slice(0, 1)),
  )
  await expect.element(screen.getByText(/Reference: abc/)).toBeVisible()
  expect(screen.getByRole('button', { name: 'Create the first one' }).query()).toBeNull()

  // Act
  await screen.getByRole('button', { name: 'Try again' }).click()

  // Assert
  await expect.element(screen.getByRole('link', { name: /Acme Corp/ })).toBeVisible()
  expect(notifier.error).not.toHaveBeenCalled()
})

test.each([360, 1280])('TenantList_AnyTextAt%ipx_KeepsAllCardsTheSameSize', async (width) => {
  // Arrange
  await page.viewport(width, 900)

  // Act
  const { screen } = await renderList(() => Response.json(tenants))
  await expect.element(screen.getByRole('link', { name: /Acme Corp/ })).toBeVisible()

  // Assert
  const cards = screen
    .getByRole('listitem')
    .elements()
    .map((card) => card.getBoundingClientRect())
  expect(cards).toHaveLength(5)
  expect(new Set(cards.map((card) => Math.round(card.width))).size).toBe(1)
  expect(new Set(cards.map((card) => Math.round(card.height))).size).toBe(1)
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(width)
  const long = screen.getByText('Long text.', { exact: false }).element()
  expect(long.scrollHeight).toBeGreaterThan(long.clientHeight)
  const link = screen.getByRole('link', { name: /yyy/ }).element()
  expect(link.scrollHeight).toBeLessThanOrEqual(link.clientHeight)
})
