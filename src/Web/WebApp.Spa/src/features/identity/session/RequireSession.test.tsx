import { createMemoryRouter } from 'react-router'
import { RouterProvider } from 'react-router/dom'
import { expect, test, vi } from 'vitest'

import { createApiClient } from '@/shared/http/apiClient'
import { loginBehavior } from '@/shared/mediator/loginBehavior'
import { Mediator } from '@/shared/mediator/mediator'
import { renderWithServices, testServices } from '@/shared/testing/services'
import { sessionBody } from '@/shared/testing/session'

import { registerSession, RequireSession } from '.'

function renderGuard(respond: () => Response, redirects = true) {
  const fetch = vi.fn(async () => respond())
  const login = { start: vi.fn(() => redirects) }
  const mediator = new Mediator([loginBehavior(login)])
  registerSession(mediator, {
    bff: createApiClient({ fetch, getTenant: () => undefined, basePath: '/bff' }),
  })
  const router = createMemoryRouter([
    { Component: RequireSession, children: [{ path: '/', element: <p>Private page</p> }] },
  ])
  const screen = renderWithServices(
    <RouterProvider router={router} />,
    testServices({ mediator, login }),
  )

  return { screen, fetch, login }
}

const signedIn = () => Response.json(sessionBody)
const signedOut = () => new Response(null, { status: 401 })

test('RequireSession_SignedIn_ShowsThePage', async () => {
  // Act
  const { screen, fetch } = renderGuard(signedIn)

  // Assert
  await expect.element((await screen).getByText('Private page')).toBeVisible()
  expect(fetch).toHaveBeenCalledWith('/bff/session', expect.anything())
})

test('RequireSession_SignedOut_SendsToLoginWithoutShowingThePage', async () => {
  // Act
  const { screen, login } = renderGuard(signedOut)
  const rendered = await screen

  // Assert
  await expect.poll(() => login.start.mock.calls.length).toBe(1)
  await expect.element(rendered.getByText('Loading', { exact: true })).toBeInTheDocument()
  expect(rendered.getByText('Private page').query()).toBeNull()
})

test('RequireSession_LoginKeepsFailing_ShowsAnErrorInsteadOfLooping', async () => {
  // Act
  const { screen } = renderGuard(signedOut, false)

  // Assert
  await expect
    .element((await screen).getByRole('alert').getByText('You are not signed in.'))
    .toBeVisible()
})
