import { expect, test, vi } from 'vitest'
import { page } from 'vitest/browser'

import '@/shared/styles/global.css'

import { createApiClient } from '@/shared/http/apiClient'
import { errorToastBehavior } from '@/shared/mediator/errorToastBehavior'
import { Mediator } from '@/shared/mediator/mediator'
import { renderWithServices, testServices } from '@/shared/testing/services'
import { profileBody } from '@/shared/testing/session'

import { RegisterPage, registerRegistration } from '.'

const defaults = { email: 'ada@example.com', firstName: 'Ada', lastName: 'Lovelace' }
const withoutEmail = { ...defaults, email: '' }
const created = () => Response.json(profileBody)

function problem(status: number, body: object = {}) {
  return () => Response.json(body, { status })
}

async function renderPage(respond: () => Response | Promise<Response>, prefill = defaults) {
  const fetch = vi.fn<typeof globalThis.fetch>(async () => respond())
  const notifier = { error: vi.fn(), success: vi.fn() }
  const onSettled = vi.fn()
  const mediator = new Mediator([errorToastBehavior(notifier)])
  const bff = createApiClient({ fetch })
  registerRegistration(mediator, { bff })
  const screen = await renderWithServices(
    <RegisterPage defaults={prefill} onSettled={onSettled} />,
    testServices({ mediator, notifier }),
  )
  const submit = () => screen.getByRole('button', { name: 'Complete registration' }).click()

  return { screen, fetch, notifier, onSettled, submit }
}

test('RegisterPage_Opened_IsPrefilledAndOffersSignOut', async () => {
  // Act
  const { screen } = await renderPage(created)

  // Assert
  await expect.element(screen.getByLabelText('Email')).toHaveValue('ada@example.com')
  await expect.element(screen.getByLabelText('First name')).toHaveValue('Ada')
  await expect.element(screen.getByLabelText('Last name')).toHaveValue('Lovelace')
  await expect
    .element(screen.getByRole('link', { name: 'Sign out' }))
    .toHaveAttribute('href', '/bff/logout')
})

test.each([390, 1024])('RegisterPage_Width%i_SubmitButtonIsAsWideAsTheFields', async (width) => {
  // Arrange
  await page.viewport(width, 800)

  // Act
  const { screen } = await renderPage(created)

  // Assert
  const button = screen.getByRole('button', { name: 'Complete registration' }).element()
  const field = screen.getByLabelText('Last name').element()
  expect(button.getBoundingClientRect().width).toBe(field.getBoundingClientRect().width)
})

test('RegisterPage_EmailFromTheSession_CannotBeChanged', async () => {
  // Act
  const { screen } = await renderPage(created)

  // Assert
  await expect.element(screen.getByLabelText('Email')).toHaveAttribute('readonly')
  await expect.element(screen.getByLabelText('First name')).not.toHaveAttribute('readonly')
})

test.each(['', '  '])('RegisterPage_SessionWithoutEmail"%s"_TakesTheTypedOne', async (email) => {
  // Arrange
  const { screen, fetch, submit } = await renderPage(created, { ...defaults, email })
  await screen.getByLabelText('Email').fill('grace@example.com')

  // Act
  await submit()

  // Assert
  await expect.poll(() => fetch.mock.calls.length).toBe(1)
  expect(JSON.parse(String(fetch.mock.calls[0]?.[1]?.body))).toMatchObject({
    email: 'grace@example.com',
  })
})

test('RegisterPage_Opened_SaysWhyTheProfileIsNeeded', async () => {
  // Act
  const { screen } = await renderPage(created)

  // Assert
  await expect
    .element(screen.getByRole('form', { name: 'Complete your profile' }))
    .toHaveAccessibleDescription(
      'We need your name and email to set up your account. Then you can create or open a workspace.',
    )
})

test('RegisterPage_ValidInput_RegistersAndReportsSuccess', async () => {
  // Arrange
  const { screen, fetch, notifier, onSettled, submit } = await renderPage(created)
  await screen.getByLabelText('First name').fill(' Grace ')

  // Act
  await submit()

  // Assert
  await expect.poll(() => onSettled.mock.calls.length).toBe(1)
  expect(fetch).toHaveBeenCalledWith('/bff/profile', expect.anything())
  expect(JSON.parse(String(fetch.mock.calls[0]?.[1]?.body))).toEqual({
    ...defaults,
    firstName: 'Grace',
  })
  expect(notifier.success).toHaveBeenCalledWith('Registration successful', 'Welcome!')
})

test('RegisterPage_InvalidInput_ShowsMessagesAndSendsNothing', async () => {
  // Arrange
  const prefill = { email: '', firstName: '', lastName: '' }
  const { screen, fetch, submit } = await renderPage(created, prefill)

  // Act
  await submit()

  // Assert
  await expect.element(screen.getByText('Email is required.')).toBeVisible()
  await expect.element(screen.getByText('First name is required.')).toBeVisible()
  await expect.element(screen.getByLabelText('Last name')).toHaveAttribute('aria-invalid', 'true')
  await expect
    .element(screen.getByLabelText('Email'))
    .toHaveAccessibleDescription('Email is required.')
  expect(fetch).not.toHaveBeenCalled()
})

test('RegisterPage_CorrectedInput_RemovesItsMessage', async () => {
  // Arrange
  const { screen, submit } = await renderPage(created, { ...defaults, firstName: '' })
  await submit()
  await expect.element(screen.getByText('First name is required.')).toBeVisible()

  // Act
  await screen.getByLabelText('First name').fill('Ada')

  // Assert
  await expect.element(screen.getByText('First name is required.')).not.toBeInTheDocument()
})

test('RegisterPage_ApiValidationErrors_ShowsThemByTheirFields', async () => {
  // Arrange
  const errors = { email: ['Email is taken.'], lastName: ['Too odd.'], other: ['Not today.'] }
  const { screen, notifier, submit } = await renderPage(problem(400, { errors }))

  // Act
  await submit()

  // Assert
  await expect
    .element(screen.getByLabelText('Email'))
    .toHaveAccessibleDescription('Email is taken.')
  await expect.element(screen.getByLabelText('Last name')).toHaveAccessibleDescription('Too odd.')
  await expect.element(screen.getByRole('alert')).toHaveTextContent('Not today.')
  expect(notifier.error).not.toHaveBeenCalled()
})

test.each([
  [409, { detail: "User with email 'ada@example.com' already exists." }, /already exists/],
  [500, { traceId: 'abc' }, /Something went wrong on the server/],
])('RegisterPage_Failure%i_ShowsAToastAndKeepsTheInput', async (status, body, message) => {
  // Arrange
  const { screen, notifier, onSettled, submit } = await renderPage(problem(status, body))

  // Act
  await submit()

  // Assert
  await expect.poll(() => onSettled.mock.calls.length).toBe(1)
  expect(notifier.error).toHaveBeenCalledWith(
    'Registration was not completed',
    expect.stringMatching(message),
  )
  expect(notifier.success).not.toHaveBeenCalled()
  await expect.element(screen.getByLabelText('First name')).toHaveValue('Ada')
})

test('RegisterPage_ConnectionLost_WarnsThatItMayHaveBeenSaved', async () => {
  // Arrange
  const { notifier, submit } = await renderPage(() => Promise.reject(new TypeError('offline')))

  // Act
  await submit()

  // Assert
  await expect.poll(() => notifier.error.mock.calls.length).toBe(1)
  expect(notifier.error).toHaveBeenCalledWith(
    expect.stringMatching(/.+/),
    expect.stringMatching(/may still have been saved/),
  )
})

test('RegisterPage_WhileSending_LocksTheForm', async () => {
  // Arrange
  const { screen, fetch, submit } = await renderPage(() => new Promise<Response>(() => {}))

  // Act
  await submit()
  await screen.getByRole('button', { name: 'Registering' }).click({ force: true })

  // Assert
  await expect.element(screen.getByLabelText('First name')).toBeDisabled()
  expect(screen.getByRole('button', { name: 'Cancel' }).query()).toBeNull()
  expect(fetch).toHaveBeenCalledTimes(1)
})

test('RegisterPage_CancelledAfterFourSeconds_UnlocksAndKeepsTheInput', async () => {
  // Arrange
  vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout', 'Date'] })
  const { screen, notifier, submit } = await renderPage(() => new Promise<Response>(() => {}))
  await submit()
  await vi.advanceTimersByTimeAsync(4000)

  // Act
  await screen.getByRole('button', { name: 'Cancel' }).click()
  await vi.advanceTimersByTimeAsync(0)

  // Assert
  await expect.element(screen.getByLabelText('First name')).toBeEnabled()
  await expect.element(screen.getByLabelText('First name')).toHaveValue('Ada')
  expect(notifier.error).toHaveBeenCalledWith(expect.stringMatching(/may still have been saved/))
  vi.useRealTimers()
})

test('RegisterPage_CorrectedAfterApiError_RemovesOnlyThatMessage', async () => {
  // Arrange
  const errors = { email: ['Email is taken.'], lastName: ['Too odd.'] }
  const { screen, submit } = await renderPage(problem(400, { errors }), withoutEmail)
  await screen.getByLabelText('Email').fill('ada@example.com')
  await submit()
  await expect.element(screen.getByText('Email is taken.')).toBeVisible()

  // Act
  await screen.getByLabelText('Email').fill('grace@example.com')

  // Assert
  await expect.element(screen.getByText('Email is taken.')).not.toBeInTheDocument()
  await expect.element(screen.getByLabelText('Email')).toHaveAttribute('aria-invalid', 'false')
  await expect.element(screen.getByText('Too odd.')).toBeVisible()
})

test('RegisterPage_SentAgainAfterAnEdit_ShowsTheApiErrorAgain', async () => {
  // Arrange
  const errors = { email: ['Email is taken.'] }
  const { screen, submit } = await renderPage(problem(400, { errors }), withoutEmail)
  await screen.getByLabelText('Email').fill('ada@example.com')
  await submit()
  await screen.getByLabelText('Email').fill('grace@example.com')
  await expect.element(screen.getByText('Email is taken.')).not.toBeInTheDocument()

  // Act
  await submit()

  // Assert
  await expect.element(screen.getByText('Email is taken.')).toBeVisible()
})
