import { useState } from 'react'
import { expect, test, vi } from 'vitest'

import { createApiClient } from '@/shared/http/apiClient'
import { Mediator } from '@/shared/mediator/mediator'
import { renderWithServices, testServices } from '@/shared/testing/services'

import { registerPermissions, usePermissions } from '.'

type Respond = (tenant: string | null) => Response | Promise<Response>

function Probe({ onSwitch }: { onSwitch: () => void }) {
  const [, setSwitches] = useState(0)
  const { data, isError } = usePermissions()

  function switchWorkspace() {
    onSwitch()
    setSwitches((count) => count + 1)
  }

  return (
    <>
      <button onClick={switchWorkspace}>Switch</button>
      <p>{data ? data.join(' ') || 'none' : 'unknown'}</p>
      {isError && <p>failed</p>}
    </>
  )
}

// Like the app, which takes the tenant from the address and sends it as `x-tenant`.
async function renderProbe(respond: Respond, first: string | undefined = 'acme') {
  let tenant = first
  const getTenant = () => tenant
  const fetch = vi.fn<typeof globalThis.fetch>(async (_, init) =>
    respond(new Headers(init?.headers).get('x-tenant')),
  )
  const api = createApiClient({ fetch, getTenant })
  const mediator = new Mediator()
  registerPermissions(mediator, { api })
  const services = testServices({ mediator, getTenant })
  const screen = await renderWithServices(<Probe onSwitch={() => (tenant = 'beta')} />, services)

  return { screen, fetch }
}

const answer = (tenant: string, ...permissions: string[]) => Response.json({ tenant, permissions })

test('usePermissions_AnswerForTheWorkspace_ReturnsItsPermissions', async () => {
  // Act
  const { screen, fetch } = await renderProbe(() => answer('Acme', 'workspace.admin.access'))

  // Assert
  await expect.element(screen.getByText('workspace.admin.access')).toBeVisible()
  expect(fetch).toHaveBeenCalledWith('/api/users/me/permissions', expect.anything())
})

test('usePermissions_AnswerForAnotherWorkspace_ReturnsNone', async () => {
  // Act
  const { screen } = await renderProbe(() => answer('beta', 'workspace.admin.access'))

  // Assert
  await expect.element(screen.getByText('none')).toBeVisible()
})

test.each([
  [400, 'TENANT_NOT_RESOLVED'],
  [403, 'FORBIDDEN'],
])('usePermissions_Answer%i%s_ReturnsNone', async (status, errorCode) => {
  // Act
  const { screen } = await renderProbe(() => Response.json({ errorCode }, { status }))

  // Assert
  await expect.element(screen.getByText('none')).toBeVisible()
})

test('usePermissions_OtherFailure_ReturnsNothing', async () => {
  // Act
  const { screen } = await renderProbe(() => Response.json({}, { status: 500 }))

  // Assert
  await expect.element(screen.getByText('failed')).toBeVisible()
  await expect.element(screen.getByText('unknown')).toBeVisible()
})

test('usePermissions_NoWorkspace_AsksNothing', async () => {
  // Act
  const { screen, fetch } = await renderProbe(() => answer('acme'), '')

  // Assert
  await expect.element(screen.getByText('none')).toBeVisible()
  expect(fetch).not.toHaveBeenCalled()
})

test('usePermissions_WorkspaceSwitched_DoesNotReuseTheOtherPermissions', async () => {
  // Arrange: the second workspace does not answer yet
  const { screen } = await renderProbe((tenant) =>
    tenant === 'acme' ? answer('acme', 'workspace.admin.access') : new Promise<Response>(() => {}),
  )
  await expect.element(screen.getByText('workspace.admin.access')).toBeVisible()

  // Act
  await screen.getByRole('button', { name: 'Switch' }).click()

  // Assert
  await expect.element(screen.getByText('unknown')).toBeVisible()
})
