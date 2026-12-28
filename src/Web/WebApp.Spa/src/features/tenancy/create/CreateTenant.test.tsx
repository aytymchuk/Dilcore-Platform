import { expect, test, vi } from 'vitest'
import { userEvent } from 'vitest/browser'

import { renderSlice, tenantBody } from '@/shared/testing/tenancy'

import { CreateTenant, registerCreateTenant } from '.'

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
  const submit = () => screen.getByRole('button', { name: 'Create', exact: true }).click()

  return { ...rendered, onSettled, open, name, description, submit }
}

test('CreateTenant_ValidInput_CreatesConfirmsAndCloses', async () => {
  // Arrange
  const form = await openForm(created)
  await form.name.fill(' Acme Corp ')
  await form.description.fill('Rockets')

  // Act
  await form.submit()

  // Assert
  await expect.element(form.screen.getByRole('dialog')).not.toBeInTheDocument()
  expect(form.fetch).toHaveBeenCalledWith('/api/tenants', expect.anything())
  const body = JSON.parse(String(form.fetch.mock.calls[0]?.[1]?.body))
  expect(body).toEqual({ name: 'Acme Corp', description: 'Rockets' })
  expect(form.notifier.success).toHaveBeenCalledWith('Workspace created.')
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
  await expect.element(form.description).toHaveAccessibleDescription('Too odd.')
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
  expect(form.notifier.error).toHaveBeenCalledWith('Tenant already exists')
  expect(form.notifier.success).not.toHaveBeenCalled()
  await expect.element(form.name).toHaveValue('Acme')
})

test('CreateTenant_WhileSending_CannotBeSentAgain', async () => {
  // Arrange
  const form = await openForm(() => new Promise<Response>(() => {}))
  await form.name.fill('Acme')
  await form.submit()
  await expect.element(form.screen.getByRole('button', { name: 'Creating…' })).toBeDisabled()

  // Act
  await form.name.click()
  await userEvent.keyboard('{Enter}')

  // Assert
  expect(form.fetch).toHaveBeenCalledTimes(1)
})

test('CreateTenant_ClosedWhileSending_CancelsAndOpensEmptyAgain', async () => {
  // Arrange
  const form = await openForm(() => new Promise<Response>(() => {}))
  await form.name.fill('Acme')
  await form.submit()
  await expect.poll(() => form.fetch.mock.calls.length).toBe(1)

  // Act
  await form.screen.getByRole('button', { name: 'Cancel' }).click()
  await form.open()

  // Assert
  expect(form.fetch.mock.calls[0]?.[1]?.signal?.aborted).toBe(true)
  await expect.element(form.name).toHaveValue('')
  await expect
    .element(form.screen.getByRole('button', { name: 'Create', exact: true }))
    .toBeEnabled()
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
