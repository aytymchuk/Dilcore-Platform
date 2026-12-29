import { beforeEach, expect, test, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'

import '@/shared/styles/global.css'
import { createApiClient } from '@/shared/http/apiClient'
import { Mediator } from '@/shared/mediator/mediator'
import { errorToastBehavior } from '@/shared/mediator/errorToastBehavior'
import { renderWithServices, testServices } from '@/shared/testing/services'

import { CreateEntity, registerCreateEntity } from '.'

type Respond = (path: string) => Response | Promise<Response>

const bases = () => Response.json({ items: [{ id: 'c', name: 'Contact', fieldCount: 4 }] })
const created = () => Response.json({ id: 'new' })
const answer: Respond = (path) => (path.endsWith('/entity-bases') ? bases() : created())

function refusal(errorCode: string, detail: string) {
  return () => Response.json({ errorCode, detail }, { status: 409 })
}

async function openPopup(respond: Respond = answer) {
  const fetch = vi.fn<typeof globalThis.fetch>(async (input) => respond(String(input)))
  const notifier = { error: vi.fn(), success: vi.fn() }
  const mediator = new Mediator([errorToastBehavior(notifier)])
  registerCreateEntity(mediator, { bff: createApiClient({ fetch }) })
  const services = testServices({ mediator, notifier, getTenant: () => 'acme' })
  const onCreated = vi.fn()
  await renderWithServices(<CreateEntity workspace="acme" onCreated={onCreated} />, services)
  await page.getByRole('button', { name: 'Create entity' }).click()
  const name = page.getByRole('textbox', { name: 'Name', exact: true })
  const schemaName = page.getByRole('textbox', { name: 'Schema name' })
  const submit = () =>
    page.getByRole('dialog').getByRole('button', { name: 'Create entity' }).click()
  const sent = () => JSON.parse(String(fetch.mock.calls.at(-1)?.[1]?.body))

  return { fetch, notifier, onCreated, name, schemaName, submit, sent }
}

beforeEach(async () => {
  await page.viewport(1024, 800)
})

test('CreateEntity_Opened_ExplainsAnEntityAndItsDescription', async () => {
  // Act
  await openPopup()

  // Assert
  await expect
    .element(page.getByRole('dialog'))
    .toHaveAccessibleDescription(/An entity is something you keep track of/)
  await expect
    .element(page.getByRole('textbox', { name: 'Description' }))
    .toHaveAccessibleDescription('Optional. It helps people and the assistant find this entity.')
  expect(page.getByRole('combobox').query()).toBeNull()
})

test('CreateEntity_NameAndEnter_ShowsTheSchemaNameAndLeavesItToTheApi', async () => {
  // Arrange
  const popup = await openPopup()
  await popup.name.fill('Osoba kontaktowa')
  await expect.element(page.getByText('Schema name: osobaKontaktowa')).toBeVisible()

  // Act
  await userEvent.keyboard('{Enter}')

  // Assert
  await expect.element(page.getByRole('dialog')).not.toBeInTheDocument()
  expect(popup.sent()).toEqual({ name: 'Osoba kontaktowa', description: '', baseOnly: false })
  expect(popup.onCreated).toHaveBeenCalledWith('new')
  expect(popup.notifier.success).toHaveBeenCalledWith('Entity created', 'Osoba kontaktowa')
})

test('CreateEntity_NoName_SaysSoBelowTheFieldAndSendsNothing', async () => {
  // Arrange
  const popup = await openPopup()

  // Act
  await popup.submit()

  // Assert
  await expect.element(popup.name).toHaveAccessibleDescription('Name is required.')
  expect(popup.fetch).not.toHaveBeenCalled()
})

test('CreateEntity_EditedSchemaName_SendsIt', async () => {
  // Arrange
  const popup = await openPopup()
  await popup.name.fill('Order')
  await page.getByRole('button', { name: 'Edit schema name' }).click()
  await expect.element(popup.schemaName).toHaveValue('order')
  await popup.schemaName.fill('salesOrder')

  // Act
  await popup.submit()

  // Assert
  await expect.element(page.getByRole('dialog')).not.toBeInTheDocument()
  expect(popup.sent()).toMatchObject({ name: 'Order', schemaName: 'salesOrder' })
})

test('CreateEntity_NameWithOtherLetters_AsksForASchemaName', async () => {
  // Arrange
  const popup = await openPopup()
  await popup.name.fill('Zamówienie')

  // Act
  await popup.submit()

  // Assert
  await expect.element(popup.schemaName).toHaveValue('')
  await expect.element(popup.schemaName).toHaveAccessibleDescription(/Schema name is required\./)
  expect(popup.fetch).not.toHaveBeenCalled()
})

test.each(['Zamówienie', 'Type', '2024 orders'])(
  'CreateEntity_%s_SaysWhyASchemaNameIsAskedFor',
  async (typed) => {
    // Arrange
    const popup = await openPopup()

    // Act
    await popup.name.fill(typed)

    // Assert
    await expect.element(popup.schemaName).toHaveAccessibleDescription(/We cannot make one/)
  },
)

test('CreateEntity_InvalidSchemaName_SaysWhatItMayHold', async () => {
  // Arrange
  const popup = await openPopup()
  await popup.name.fill('Zamówienie')
  await popup.schemaName.fill('Zamówienie')

  // Act
  await popup.submit()

  // Assert
  await expect.element(popup.schemaName).toHaveAccessibleDescription(/Start with a small letter/)
  expect(popup.fetch).not.toHaveBeenCalled()
})

test('CreateEntity_TakenName_SaysSoByTheNameUntilItChanges', async () => {
  // Arrange
  const popup = await openPopup(refusal('ENTITY_SCHEMA_NAME_TAKEN', 'Taken.'))
  await popup.name.fill('Order')

  // Act
  await popup.submit()

  // Assert
  const message = page.getByText('An entity called Order already exists.', { exact: false })
  await expect.element(message).toBeVisible()
  expect(popup.notifier.error).not.toHaveBeenCalled()
  await popup.name.fill('Orders')
  await expect.element(message).not.toBeInTheDocument()
})

test('CreateEntity_TakenTypedSchemaName_NamesTheSchemaName', async () => {
  // Arrange
  const popup = await openPopup(refusal('ENTITY_SCHEMA_NAME_TAKEN', 'Taken.'))
  await popup.name.fill('Zamówienie')
  await popup.schemaName.fill('order')

  // Act
  await popup.submit()

  // Assert
  const message = page.getByText('The schema name order is already used.', { exact: false })
  await expect.element(message).toBeVisible()
})

test('CreateEntity_BusyModel_SaysSoAndKeepsWhatWasTyped', async () => {
  // Arrange
  const busy = 'Another change to the model is still in progress. Try again.'
  const popup = await openPopup(refusal('CONFLICT', busy))
  await popup.name.fill('Order')

  // Act
  await popup.submit()

  // Assert
  await expect
    .poll(() => popup.notifier.error.mock.calls)
    .toEqual([['Entity was not created', busy]])
  await expect.element(popup.name).toHaveValue('Order')
})

test('CreateEntity_MoreOptions_BasesItOnAnotherAndOnlyAsABase', async () => {
  // Arrange
  const popup = await openPopup()
  await popup.name.fill('Customer')
  await page.getByRole('button', { name: 'More options' }).click()
  const basis = page.getByRole('combobox', { name: 'Based on' })
  await basis.selectOptions('Contact')
  await expect
    .element(basis)
    .toHaveAccessibleDescription('It gets the 4 fields of Contact. This cannot be changed later.')
  await page.getByRole('checkbox', { name: 'Use only as a base for other entities' }).click()

  // Act
  await popup.submit()

  // Assert
  await expect.element(page.getByRole('dialog')).not.toBeInTheDocument()
  expect(popup.sent()).toMatchObject({ basedOn: 'c', baseOnly: true })
})

test('CreateEntity_Cancelled_ForgetsWhatWasTyped', async () => {
  // Arrange
  const popup = await openPopup()
  await popup.name.fill('Order')

  // Act
  await page.getByRole('button', { name: 'Cancel' }).click()
  await page.getByRole('button', { name: 'Create entity' }).click()

  // Assert
  await expect.element(popup.name).toHaveValue('')
})

test('CreateEntity_BasesNotLoaded_TryingAgainDoesNotCreate', async () => {
  // Arrange
  const popup = await openPopup(() => Response.json({}, { status: 500 }))
  await popup.name.fill('Order')
  await page.getByRole('button', { name: 'More options' }).click()

  // Act
  await page.getByRole('button', { name: 'Try again' }).click()

  // Assert
  await expect.poll(() => popup.fetch.mock.calls).toHaveLength(2)
  const asked = popup.fetch.mock.calls.map(([path]) => String(path))
  expect(asked).toEqual(Array(2).fill('/bff/workspaces/acme/entity-bases'))
})
