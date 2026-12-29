import { expect, test } from 'vitest'

import { renderSlice, tenantBody } from '@/shared/testing/tenancy'

import { registerCurrentTenant, WorkspacePage } from '.'

const unavailable = 'Workspace not available'

function renderPage(respond: () => Response | Promise<Response>, tenant = 'acme-corp') {
  return renderSlice(<WorkspacePage tenant={tenant} />, registerCurrentTenant, respond)
}

test('WorkspacePage_Loaded_ShowsNameAndDescription', async () => {
  // Arrange
  const body = tenantBody('Acme Corp', 'acme-corp', 'Rockets and anvils.')

  // Act
  const { screen, fetch } = await renderPage(() => Response.json(body))

  // Assert
  await expect.element(screen.getByRole('heading', { name: 'Acme Corp' })).toBeVisible()
  expect(screen.getByText('acme-corp').query()).toBeNull()
  await expect.element(screen.getByText('Rockets and anvils.')).toBeVisible()
  expect(screen.getByRole('button').query()).toBeNull()
  expect(fetch).toHaveBeenCalledWith('/bff/workspaces/acme-corp', expect.anything())
})

test('WorkspacePage_NoDescription_ShowsTheNameAlone', async () => {
  // Act
  const { screen } = await renderPage(() => Response.json(tenantBody('Acme', 'acme-corp')))

  // Assert
  await expect.element(screen.getByRole('heading', { name: 'Acme' })).toBeVisible()
  expect(screen.container.querySelector('p')).toBeNull()
})

test.each([
  [400, 'TENANT_NOT_RESOLVED'],
  [403, 'FORBIDDEN'],
  [404, 'NOT_FOUND'],
])('WorkspacePage_Answer%i%s_ShowsUnavailableWithoutButtons', async (status, errorCode) => {
  // Act
  const { screen } = await renderPage(() => Response.json({ errorCode }, { status }))

  // Assert
  const message = screen.getByRole('alert')
  await expect.element(message.getByRole('heading', { name: unavailable })).toBeVisible()
  expect(screen.getByRole('link').query()).toBeNull()
  expect(screen.getByRole('button').query()).toBeNull()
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
