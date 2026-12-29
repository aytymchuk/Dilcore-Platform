import { expect, test, vi } from 'vitest'

import { renderSlice, tenantBody } from '@/shared/testing/tenancy'

import { AvailableWorkspace, registerCurrentTenant, WorkspacePage } from '.'

const unavailable = 'Workspace not available'
const forbidden = () => Response.json({ errorCode: 'FORBIDDEN' }, { status: 403 })

async function renderWorkspace(respond: () => Response) {
  const onUnavailable = vi.fn()
  const workspace = (
    <AvailableWorkspace tenant="acme-corp" onUnavailable={onUnavailable}>
      <WorkspacePage tenant="acme-corp">{({ name }) => <h1>{name}</h1>}</WorkspacePage>
    </AvailableWorkspace>
  )
  const rendered = await renderSlice(workspace, registerCurrentTenant, respond)

  return { ...rendered, onUnavailable }
}

test('AvailableWorkspace_Refused_SaysSoAndReportsIt', async () => {
  // Act
  const { screen, onUnavailable } = await renderWorkspace(forbidden)

  // Assert
  await expect.element(screen.getByRole('heading', { name: unavailable })).toBeVisible()
  await expect.poll(() => onUnavailable.mock.calls.length).toBe(1)
})

test('AvailableWorkspace_Available_ReportsNothing', async () => {
  // Act
  const { screen, onUnavailable } = await renderWorkspace(() =>
    Response.json(tenantBody('Acme Corp', 'acme-corp')),
  )

  // Assert
  await expect.element(screen.getByRole('heading', { name: 'Acme Corp' })).toBeVisible()
  expect(onUnavailable).not.toHaveBeenCalled()
})

test('AvailableWorkspace_ReloadFailsAfterUnavailable_OffersRetry', async () => {
  // Arrange
  let isBroken = false
  const { screen, services } = await renderWorkspace(() =>
    isBroken ? Response.json({}, { status: 500 }) : forbidden(),
  )
  await expect.element(screen.getByRole('heading', { name: unavailable })).toBeVisible()
  isBroken = true

  // Act
  await services.queryClient.invalidateQueries()

  // Assert
  await expect.element(screen.getByRole('button', { name: 'Try again' })).toBeVisible()
  expect(screen.getByRole('heading', { name: unavailable }).query()).toBeNull()
})
