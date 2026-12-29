import { expect, test, vi } from 'vitest'
import { userEvent } from 'vitest/browser'

import { renderSlice, tenantBody } from '@/shared/testing/tenancy'

import { CreateTenant, registerCreateTenant } from '.'

const intro =
  'A workspace keeps your data, pages and team in one place. Name it after your company or project.'
const hint = 'Optional. Say what this workspace is for.'
const created = () => Response.json(tenantBody('Acme Corp', 'acme-corp'), { status: 201 })

async function openForm(respond: () => Response | Promise<Response>) {
  const onSettled = vi.fn()
  const rendered = await renderSlice(
    <CreateTenant onSettled={onSettled} />,
    registerCreateTenant,
    respond,
  )
  const { screen } = rendered
  const open = () => screen.getByRole('button', { name: 'Create workspace' }).click()
  await open()
  const name = screen.getByLabelText('Name')
  const description = screen.getByLabelText('Description')
  const submit = () =>
    screen.getByRole('dialog').getByRole('button', { name: 'Create workspace' }).click()

  return { ...rendered, onSettled, open, name, description, submit }
}

test('CreateTenant_Opened_SaysWhatToDoAndWhatTheDescriptionIsFor', async () => {
  // Act
  const form = await openForm(created)

  // Assert
  await expect.element(form.screen.getByRole('dialog')).toHaveAccessibleDescription(intro)
  await expect.element(form.description).toHaveAccessibleDescription(hint)
})

test('CreateTenant_ValidInput_CreatesConfirmsAndCloses', async () => {
  // Arrange
  const form = await openForm(created)
  await form.name.fill(' Acme Corp ')
  await form.description.fill('Rockets')

  // Act
  await form.submit()

  // Assert
  await expect.element(form.screen.getByRole('dialog')).not.toBeInTheDocument()
  expect(form.fetch).toHaveBeenCalledWith('/bff/workspaces', expect.anything())
  const body = JSON.parse(String(form.fetch.mock.calls[0]?.[1]?.body))
  expect(body).toEqual({ name: 'Acme Corp', description: 'Rockets' })
  expect(form.notifier.success).toHaveBeenCalledWith('Workspace created', 'Acme Corp is ready.')
  expect(form.onSettled).toHaveBeenCalled()
})

test('CreateTenant_InvalidInput_ShowsMessagesAndSendsNothing', async () => {
  // Arrange
  const form = await openForm(created)

  // Act
  await form.submit()

  // Assert
  await expect.element(form.name).toHaveAccessibleDescription('Name is required.')
  expect(form.fetch).not.toHaveBeenCalled()
})

test('CreateTenant_ApiValidationErrors_ShowsThemByTheirFields', async () => {
  // Arrange
  const errors = { name: ['Name is odd.'], description: ['Too odd.'], other: ['Not today.'] }
  const form = await openForm(() => Response.json({ errors }, { status: 400 }))
  await form.name.fill('Acme')

  // Act
  await form.submit()

  // Assert
  await expect.element(form.name).toHaveAccessibleDescription('Name is odd.')
  await expect.element(form.description).toHaveAccessibleDescription(`${hint} Too odd.`)
  await expect.element(form.screen.getByRole('alert')).toHaveTextContent('Not today.')
  expect(form.notifier.error).not.toHaveBeenCalled()
})

test('CreateTenant_NameTaken_ShowsAToastAndKeepsTheInput', async () => {
  // Arrange
  const problem = { errorCode: 'CONFLICT', errors: [{ message: 'Tenant already exists' }] }
  const form = await openForm(() => Response.json(problem, { status: 409 }))
  await form.name.fill('Acme')

  // Act
  await form.submit()

  // Assert
  await expect.poll(() => form.onSettled.mock.calls.length).toBe(1)
  expect(form.notifier.error).toHaveBeenCalledWith(
    'Workspace was not created',
    'Tenant already exists',
  )
  expect(form.notifier.success).not.toHaveBeenCalled()
  await expect.element(form.name).toHaveValue('Acme')
})

const never = () => new Promise<Response>(() => {})

async function sendSlowly() {
  const form = await openForm(never)
  await form.name.fill('Acme')
  await form.submit()
  await expect.poll(() => form.fetch.mock.calls.length).toBe(1)

  return form
}

test('CreateTenant_WhileSending_LocksTheWholeForm', async () => {
  // Arrange
  const form = await sendSlowly()

  // Act
  await userEvent.keyboard('{Enter}')
  await userEvent.keyboard('{Escape}')
  await userEvent.click(document.body, { position: { x: 5, y: 5 }, force: true })

  // Assert
  await expect.element(form.screen.getByRole('dialog')).toBeVisible()
  await expect.element(form.name).toBeDisabled()
  await expect.element(form.description).toBeDisabled()
  await expect.element(form.screen.getByRole('button', { name: 'Cancel' })).toBeDisabled()
  await expect.element(form.screen.getByRole('button', { name: 'Close' })).toBeDisabled()
  await expect
    .element(form.screen.getByRole('button', { name: 'Creating' }))
    .toHaveAttribute('aria-disabled', 'true')
  expect(form.fetch).toHaveBeenCalledTimes(1)
})

test('CreateTenant_CancelledAfterFourSeconds_ClosesAndWarnsItMayHaveBeenSaved', async () => {
  // Arrange
  vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout', 'Date'] })
  const form = await sendSlowly()
  await vi.advanceTimersByTimeAsync(4000)

  // Act
  await form.screen.getByRole('button', { name: 'Cancel' }).click()
  await vi.advanceTimersByTimeAsync(500)
  vi.useRealTimers()
  await form.open()

  // Assert
  expect(form.fetch.mock.calls[0]?.[1]?.signal?.aborted).toBe(true)
  expect(form.notifier.error).toHaveBeenCalledWith(expect.stringMatching(/may still have been/))
  await expect.element(form.name).toHaveValue('')
  await expect.element(form.name).toBeEnabled()
})

test('CreateTenant_ClosedWithoutSending_OpensEmptyAndSaysNothing', async () => {
  // Arrange
  const form = await openForm(created)
  await form.name.fill('Acme')

  // Act
  await form.screen.getByRole('button', { name: 'Cancel' }).click()
  await form.open()

  // Assert
  await expect.element(form.name).toHaveValue('')
  expect(form.notifier.error).not.toHaveBeenCalled()
})

test('CreateTenant_Refused_ShowsAccessDeniedAndKeepsTheForm', async () => {
  // Arrange
  const form = await openForm(() => Response.json({ errorCode: 'FORBIDDEN' }, { status: 403 }))
  await form.name.fill('Acme')

  // Act
  await form.submit()

  // Assert
  await expect.poll(() => form.onSettled.mock.calls.length).toBe(1)
  expect(form.notifier.error).toHaveBeenCalledWith('Access denied')
  await expect.element(form.screen.getByRole('dialog')).toBeVisible()
  await expect.element(form.name).toHaveValue('Acme')
})

test('CreateTenant_SendingForFourSeconds_SaysWhatCancellingLeaves', async () => {
  // Arrange
  vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout', 'Date'] })
  const form = await sendSlowly()
  const note =
    'The server is waking up. This can take a minute. If you cancel, the workspace may still be created.'
  expect(form.screen.getByText(note).query()).toBeNull()

  // Act
  await vi.advanceTimersByTimeAsync(4000)

  // Assert
  await expect.element(form.screen.getByText(note)).toBeVisible()
  vi.useRealTimers()
})
