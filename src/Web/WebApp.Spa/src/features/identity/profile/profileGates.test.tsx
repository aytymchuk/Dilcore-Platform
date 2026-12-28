import { createMemoryRouter } from 'react-router'
import { RouterProvider } from 'react-router/dom'
import { expect, test, vi } from 'vitest'

import { createApiClient } from '@/shared/http/apiClient'
import { Mediator } from '@/shared/mediator/mediator'
import { renderWithServices, testServices } from '@/shared/testing/services'
import { profileBody } from '@/shared/testing/session'

import { registerProfile, RequireNoProfile, RequireProfile } from '.'

const registered = () => Response.json(profileBody)
const unregistered = () => Response.json({ errorCode: 'NOT_FOUND' }, { status: 404 })
const broken = () => Response.json({ traceId: 'abc' }, { status: 500 })
const otherNotFound = () => new Response(null, { status: 404 })

async function renderGate(path: string, respond: () => Response) {
  const fetch = vi.fn(async () => respond())
  const mediator = new Mediator()
  const api = createApiClient({ fetch, getTenant: () => undefined })
  registerProfile(mediator, { api })
  const router = createMemoryRouter(
    [
      { Component: RequireProfile, children: [{ path: '/', element: <p>Private page</p> }] },
      { Component: RequireNoProfile, children: [{ path: '/register', element: <p>Form</p> }] },
    ],
    { initialEntries: [path] },
  )
  const screen = await renderWithServices(
    <RouterProvider router={router} />,
    testServices({ mediator }),
  )

  return { screen, router, fetch }
}

test('RequireProfile_RegisteredUser_ShowsThePage', async () => {
  // Act
  const { screen, fetch } = await renderGate('/', registered)

  // Assert
  await expect.element(screen.getByText('Private page')).toBeVisible()
  expect(fetch).toHaveBeenCalledWith('/api/users/me', expect.anything())
})

test('RequireProfile_UnregisteredUser_SendsToRegistration', async () => {
  // Act
  const { screen, router } = await renderGate('/', unregistered)

  // Assert
  await expect.element(screen.getByText('Form')).toBeVisible()
  expect(router.state.location.pathname).toBe('/register')
})

test.each([broken, otherNotFound])(
  'RequireProfile_FailedLookup_ShowsAnErrorInsteadOfRegistration_%#',
  async (respond) => {
    // Act
    const { screen, router } = await renderGate('/', respond)

    // Assert
    await expect.element(screen.getByRole('button', { name: 'Try again' })).toBeVisible()
    expect(router.state.location.pathname).toBe('/')
  },
)

test('RequireNoProfile_RegisteredUser_SkipsRegistration', async () => {
  // Act
  const { screen, router } = await renderGate('/register', registered)

  // Assert
  await expect.element(screen.getByText('Private page')).toBeVisible()
  expect(router.state.location.pathname).toBe('/')
})

test('RequireNoProfile_UnregisteredUser_ShowsTheForm', async () => {
  // Act
  const { screen } = await renderGate('/register', unregistered)

  // Assert
  await expect.element(screen.getByText('Form')).toBeVisible()
})
