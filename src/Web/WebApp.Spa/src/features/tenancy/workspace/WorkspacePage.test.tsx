import { expect, test } from 'vitest'

import { renderSlice, tenantBody } from '@/shared/testing/tenancy'

import { registerCurrentTenant, WorkspacePage } from '.'

const unavailable = 'Workspace not available'

function renderPage(respond: () => Response | Promise<Response>, tenant = 'acme-corp') {
  return renderSlice(<WorkspacePage tenant={tenant} />, registerCurrentTenant, respond)
}

test('WorkspacePage_Loaded_ShowsNameSystemNameAndDescription', async () => {
  // Arrange
  const body = tenantBody('Acme Corp', 'acme-corp', 'Rockets and anvils.')

  // Act
  const { screen, fetch } = await renderPage(() => Response.json(body))

  // Assert
  await expect.element(screen.getByRole('heading', { name: 'Acme Corp' })).toBeVisible()
  await expect.element(screen.getByText('acme-corp')).toBeVisible()
  await expect.element(screen.getByText('Rockets and anvils.')).toBeVisible()
  expect(screen.getByRole('button').query()).toBeNull()
  expect(fetch).toHaveBeenCalledWith('/api/tenants/current', expect.anything())
})

test('WorkspacePage_NoDescription_SaysSo', async () => {
  // Act
  const { screen } = await renderPage(() => Response.json(tenantBody('Acme', 'acme-corp')))

  // Assert
  await expect.element(screen.getByText('No description.')).toBeVisible()
})

test.each([
  [400, 'TENANT_NOT_RESOLVED'],
  [403, 'FORBIDDEN'],
  [404, 'NOT_FOUND'],
])('WorkspacePage_Answer%i%s_ShowsUnavailableWithAWayBack', async (status, errorCode) => {
  // Act
  const { screen } = await renderPage(() => Response.json({ errorCode }, { status }))

  // Assert
  await expect.element(screen.getByRole('heading', { name: unavailable })).toBeVisible()
  await expect
    .element(screen.getByRole('link', { name: 'Back to workspaces' }))
    .toHaveAttribute('href', '/')
  expect(screen.getByRole('button', { name: 'Try again' }).query()).toBeNull()
})

test('WorkspacePage_AnotherTenantAnswers_ShowsUnavailable', async () => {
  // Act
  const { screen } = await renderPage(() => Response.json(tenantBody('Beta', 'beta-labs')))

  // Assert
  await expect.element(screen.getByRole('heading', { name: unavailable })).toBeVisible()
})

test('WorkspacePage_OtherFailure_OffersRetry', async () => {
  // Arrange
  let calls = 0
  const { screen } = await renderPage(() =>
    ++calls === 1
      ? Response.json({}, { status: 500 })
      : Response.json(tenantBody('Acme Corp', 'acme-corp')),
  )

  // Act
  await screen.getByRole('button', { name: 'Try again' }).click()

  // Assert
  await expect.element(screen.getByRole('heading', { name: 'Acme Corp' })).toBeVisible()
})
