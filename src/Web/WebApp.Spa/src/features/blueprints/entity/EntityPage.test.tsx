import { createMemoryRouter, RouterProvider } from 'react-router'
import { beforeEach, expect, test, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'

import '@/shared/styles/global.css'
import { createApiClient } from '@/shared/http/apiClient'
import { errorToastBehavior } from '@/shared/mediator/errorToastBehavior'
import { Mediator } from '@/shared/mediator/mediator'
import { renderWithServices, testServices } from '@/shared/testing/services'

import { EntityPage, registerEntity } from '.'

const order = {
  id: 'o',
  eTag: '7',
  schemaName: 'order',
  name: 'Order',
  description: 'What a customer asked us to deliver',
  tags: ['sales'],
  baseOnly: false,
  fieldCount: 0,
  fields: [] as object[],
  basedOn: null as null | { id: string; name: string },
  relationships: [] as object[],
  connects: [] as string[],
  bases: [] as { id: string; name: string; fields: object[]; relationships: object[] }[],
  basesIncomplete: false,
  derived: [] as { id: string; name: string }[],
}

type Respond = (method: string) => Response | Promise<Response>

function answer(entity: object = order): Respond {
  return () => Response.json(entity)
}

function problem(status: number, body: object) {
  return () => Response.json(body, { status })
}

// Answers reading with the entity, and everything else with `change`.
function changing(change: Respond, entity: object = order): Respond {
  return (method) => (method === 'GET' ? Response.json(entity) : change(method))
}

type Options = { at?: string; respond?: Respond; isViewOnly?: boolean }

async function open(options: Options = {}) {
  const { at = 'settings', respond = answer(), isViewOnly = false } = options
  const fetch = vi.fn<typeof globalThis.fetch>(async (_, init) => respond(init?.method ?? 'GET'))
  const notifier = { error: vi.fn(), success: vi.fn() }
  const mediator = new Mediator([errorToastBehavior(notifier)])
  registerEntity(mediator, { bff: createApiClient({ fetch }) })
  const services = testServices({ mediator, notifier, getTenant: () => 'acme' })
  const onChanged = vi.fn()
  const onDeleted = vi.fn()
  const element = (
    <EntityPage
      tenant="acme"
      listPath="/entities"
      isViewOnly={isViewOnly}
      onChanged={onChanged}
      onDeleted={onDeleted}
    />
  )
  const router = createMemoryRouter(
    [
      { path: '/entities', element: <p>The list</p> },
      { path: '/entities/:id/:section?', element },
    ],
    { initialEntries: [`/entities/o/${at}`] },
  )
  await renderWithServices(<RouterProvider router={router} />, services)
  const requests = (method: string) => fetch.mock.calls.filter(([, i]) => i?.method === method)
  const sent = (method: string) => JSON.parse(String(requests(method).at(-1)?.[1]?.body))

  const { queryClient } = services

  return { fetch, notifier, router, queryClient, onChanged, onDeleted, requests, sent }
}

const name = () => page.getByRole('textbox', { name: 'Name', exact: true })
const save = () => page.getByRole('button', { name: 'Save changes' })
const button = (label: string) => page.getByRole('button', { name: label, exact: true })
const heading = (label: string) => page.getByRole('heading', { name: label, exact: true })
const agreement = () =>
  page.getByRole('checkbox', { name: 'I understand that this cannot be undone' })

async function askToDelete() {
  await button('Delete Order').click()
  await agreement().click()
  await page.getByRole('dialog').getByRole('button', { name: 'Delete Order' }).click()
}

beforeEach(async () => {
  await page.viewport(1024, 800)
})

test('EntityPage_Opened_ShowsTheEntityAndItsSections', async () => {
  // Act
  const { fetch } = await open({ at: '' })

  // Assert
  await expect.element(heading('Order')).toBeVisible()
  await expect.element(page.getByText('order', { exact: true })).toBeVisible()
  await expect.element(page.getByText('What a customer asked us to deliver')).toBeVisible()
  await expect.element(heading('Add the first field')).toBeVisible()
  expect(fetch.mock.calls[0]?.[0]).toBe('/bff/workspaces/acme/entities/o')
})

test('EntityPage_Sections_HaveTheirOwnAddresses', async () => {
  // Arrange
  const { router } = await open({ at: 'fields' })

  // Act
  await page.getByRole('link', { name: 'Relationships' }).click()

  // Assert
  await expect.element(heading('Connect Order to other entities')).toBeVisible()
  expect(router.state.location.pathname).toBe('/entities/o/relationships')
  await page.getByRole('link', { name: 'Settings' }).click()
  await expect.element(name()).toHaveValue('Order')
  expect(router.state.location.pathname).toBe('/entities/o/settings')
})

test.each([
  ['fields', 404],
  ['nothing', 200],
])('EntityPage_%sWith%s_IsNotFound', async (at, status) => {
  // Act
  await open({ at, respond: () => Response.json(order, { status }) })

  // Assert
  await expect.element(heading('Not found')).toBeVisible()
  await expect.element(page.getByRole('link', { name: 'Back to entities' })).toBeVisible()
})

test('EntityPage_FailedLoad_SaysThatTheEntityDidNotLoad', async () => {
  // Act
  await open({ respond: problem(500, {}) })

  // Assert
  await expect.element(heading('The entity could not be loaded')).toBeVisible()
})

test('EntityPage_ViewOnly_ShowsSettingsWithNothingToChange', async () => {
  // Act
  await open({
    isViewOnly: true,
    respond: answer({ ...order, basedOn: { id: 'c', name: 'Contact' } }),
  })

  // Assert
  await expect.element(page.getByText('You can look around here.', { exact: false })).toBeVisible()
  await expect.element(page.getByRole('definition').filter({ hasText: 'Contact' })).toBeVisible()
  expect(page.getByRole('textbox').query()).toBeNull()
  expect(page.getByRole('button').elements()).toHaveLength(0)
})

test('EntityPage_ViewOnlyWithoutFields_DoesNotOfferToAddOne', async () => {
  // Act
  await open({ at: 'fields', isViewOnly: true })

  // Assert
  await expect.element(heading('No fields yet')).toBeVisible()
  expect(page.getByRole('button', { name: /field/i }).query()).toBeNull()
})

test('EntitySettings_Changed_SavesThemAndConfirms', async () => {
  // Arrange
  const saved = { ...order, name: 'Purchase', eTag: '8', tags: ['sales', 'crm'], baseOnly: true }
  const view = await open({ respond: changing(answer(saved)) })
  await expect.element(save()).toHaveAttribute('aria-disabled', 'true')
  await name().fill(' Purchase ')
  await button('Add tag').click()
  await page.getByRole('textbox', { name: 'New tag' }).fill('crm')
  await userEvent.keyboard('{Enter}')
  await page.getByRole('checkbox', { name: 'Use only as a base for other entities' }).click()

  // Act
  await save().click()

  // Assert
  await expect.element(heading('Purchase')).toBeVisible()
  expect(view.sent('PUT')).toEqual({
    eTag: '7',
    name: 'Purchase',
    description: 'What a customer asked us to deliver',
    tags: ['sales', 'crm'],
    baseOnly: true,
  })
  expect(view.notifier.success).toHaveBeenCalledWith('Changes saved', undefined)
  expect(view.onChanged).toHaveBeenCalled()
})

test('EntitySettings_TagRemovedAndOneStillTyped_SavesWhatShows', async () => {
  // Arrange
  const view = await open({ respond: changing(answer()) })
  await button('Remove tag sales').click()
  await button('Add tag').click()
  await page.getByRole('textbox', { name: 'New tag' }).fill('crm')

  // Act
  await save().click()

  // Assert
  await expect.poll(() => view.requests('PUT')).toHaveLength(1)
  expect(view.sent('PUT').tags).toEqual(['crm'])
})

test.each([
  ['', 'Name is required.'],
  ['a', 'Name must be at least 2 characters.'],
])('EntitySettings_Name%s_SaysWhatIsWrong', async (typed, message) => {
  // Arrange
  await open()

  // Act
  await name().fill(typed)

  // Assert
  await expect.element(name()).toHaveAccessibleDescription(new RegExp(message))
  await expect.element(save()).toHaveAttribute('aria-disabled', 'true')
})

test('EntitySettings_WrongTag_SaysWhatATagMayHold', async () => {
  // Arrange
  await open()
  await button('Add tag').click()

  // Act
  await page.getByRole('textbox', { name: 'New tag' }).fill('two words')

  // Assert
  await expect.element(page.getByText('A tag holds only', { exact: false })).toBeVisible()
  await expect.element(save()).toHaveAttribute('aria-disabled', 'true')
})

test('EntitySettings_SpaceTypedAtTheEnd_StaysInTheField', async () => {
  // Arrange
  await open()
  await name().click()

  // Act
  await userEvent.keyboard('{End} line')

  // Assert
  await expect.element(name()).toHaveValue('Order line')
})

test('EntitySettings_NewTagThatStartsAsOneItHas_StaysInTheField', async () => {
  // Arrange
  await open()
  await button('Add tag').click()
  const newTag = page.getByRole('textbox', { name: 'New tag' })

  // Act
  await userEvent.keyboard('sales2')

  // Assert
  await expect.element(newTag).toHaveValue('sales2')
})

test('EntitySettings_Saved_LeavesOtherEntitiesAlone', async () => {
  // Arrange
  const saved = { ...order, name: 'Purchase', eTag: '8' }
  const view = await open({ respond: changing(answer(saved)) })
  const other = ['blueprints/getEntity', 'acme', { workspace: 'acme', id: 'p' }]
  view.queryClient.setQueryData(other, { ...order, id: 'p' })
  await name().fill('Purchase')

  // Act
  await save().click()

  // Assert
  await expect.element(heading('Purchase')).toBeVisible()
  expect(view.queryClient.getQueryData(other)).toMatchObject({ id: 'p', name: 'Order' })
})

test('EntitySettings_Conflict_KeepsWhatWasTypedAndOffersTheLatest', async () => {
  // Arrange
  const latest = { ...order, description: 'Theirs', eTag: '9' }
  let isStale = true
  const respond: Respond = (method) => {
    if (method === 'GET') {
      return Response.json(isStale ? order : latest)
    }

    const conflict = problem(409, { errorCode: 'CONFLICT', detail: 'Changed.' })
    const saved = () => Response.json(latest)
    const next = isStale ? conflict : saved
    isStale = false

    return next()
  }
  const view = await open({ respond })
  await name().fill('Purchase')
  await save().click()
  await expect.element(page.getByText('Not saved.')).toBeVisible()
  expect(view.notifier.error).not.toHaveBeenCalled()

  // Act
  await button('Load latest').click()

  // Assert
  await expect.element(page.getByRole('textbox', { name: 'Description' })).toHaveValue('Theirs')
  await expect.element(name()).toHaveValue('Purchase')
  await save().click()
  await expect.poll(() => view.requests('PUT')).toHaveLength(2)
  expect(view.sent('PUT')).toMatchObject({ eTag: '9', name: 'Purchase' })
})

test('EntitySettings_LeavingWithChanges_AsksFirst', async () => {
  // Arrange
  const { router } = await open()
  await name().fill('Purchase')

  // Act
  await page.getByRole('link', { name: 'Fields' }).click()

  // Assert
  await expect.element(heading('Leave without saving?')).toBeVisible()
  expect(router.state.location.pathname).toBe('/entities/o/settings')
})

test('DeleteEntity_NotAgreed_DoesNotDelete', async () => {
  // Arrange
  const view = await open({ respond: answer({ ...order, fieldCount: 5 }) })
  await button('Delete Order').click()
  const dialog = page.getByRole('dialog')
  await expect
    .element(dialog)
    .toHaveAccessibleDescription('Order and its 5 fields will be deleted.')

  // Act
  await dialog.getByRole('button', { name: 'Delete Order' }).click({ force: true })

  // Assert
  expect(view.requests('DELETE')).toHaveLength(0)
  await button('Keep entity').click()
  await expect.element(dialog).not.toBeInTheDocument()
})

test('DeleteEntity_Agreed_DeletesConfirmsAndLeavesAlsoWithUnsavedChanges', async () => {
  // Arrange
  const view = await open({ respond: changing(() => Response.json({ id: 'o' })) })
  await name().fill('Purchase')

  // Act
  await askToDelete()

  // Assert
  await expect.poll(() => view.onDeleted).toHaveBeenCalledTimes(1)
  expect(view.notifier.success).toHaveBeenCalledWith('Entity deleted', 'Order')
})

test('DeleteEntity_Blocked_ListsWhatIsInTheWay', async () => {
  // Arrange
  const items = [
    {
      id: 'r',
      name: 'Billing customer',
      kind: 'relationship',
      relatedId: 'c',
      relatedName: 'Customer',
    },
    { id: 'v', name: 'Rush order', kind: 'basedOn' },
  ]
  const blocked = problem(409, { errorCode: 'CONFLICT', blockers: { total: 11, items } })
  const view = await open({ respond: changing(blocked) })

  // Act
  await askToDelete()

  // Assert
  await expect.element(heading('Order cannot be deleted yet')).toBeVisible()
  const dialog = page.getByRole('dialog')
  await expect
    .element(dialog)
    .toHaveAccessibleDescription('11 things still use it. Remove them first, then try again.')
  await expect.element(dialog.getByText('Relationship with Customer')).toBeVisible()
  await expect.element(dialog.getByText('Based on Order')).toBeVisible()
  await expect.element(dialog.getByText('Showing 2 of 11.')).toBeVisible()
  await expect
    .element(page.getByRole('link', { name: 'Open Billing customer' }))
    .toHaveAttribute('href', '/entities/c/relationships')
  await expect
    .element(page.getByRole('link', { name: 'Open Rush order' }))
    .toHaveAttribute('href', '/entities/v/settings')
  expect(view.notifier.error).not.toHaveBeenCalled()
  await dialog.getByRole('button', { name: 'Close' }).first().click()
  await expect.element(dialog).not.toBeInTheDocument()
})

test('DeleteEntity_HasRecords_SaysSoWithoutALink', async () => {
  // Arrange
  const items = [{ id: 'order', name: 'Order', kind: 'records' }]
  const blocked = problem(409, { errorCode: 'CONFLICT', blockers: { total: 1, items } })
  await open({ respond: changing(blocked) })

  // Act
  await askToDelete()

  // Assert
  const dialog = page.getByRole('dialog')
  await expect.element(dialog.getByText('It has records')).toBeVisible()
  await expect.element(dialog.getByRole('link')).not.toBeInTheDocument()
})

test('DeleteEntity_BusyModel_SaysSoAndStaysOpen', async () => {
  // Arrange
  const busy = 'Another change to the model is still in progress. Try again.'
  const view = await open({
    respond: changing(problem(409, { errorCode: 'CONFLICT', detail: busy })),
  })

  // Act
  await askToDelete()

  // Assert
  await expect
    .poll(() => view.notifier.error.mock.calls)
    .toEqual([['Entity was not deleted', busy]])
  await expect.element(page.getByRole('dialog')).toBeVisible()
  expect(view.onDeleted).not.toHaveBeenCalled()
})

test.each(['light', 'dark'])('EntityPage_Phone%s_FitsTheScreen', async (theme) => {
  // Arrange
  await page.viewport(390, 700)
  document.documentElement.classList.toggle('dark', theme === 'dark')
  const long = {
    ...order,
    name: 'x'.repeat(128),
    schemaName: 'y'.repeat(64),
    tags: ['z'.repeat(64)],
  }

  // Act
  await open({ respond: answer(long) })

  // Assert
  await expect.element(name()).toBeVisible()
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(390)
  document.documentElement.classList.remove('dark')
})

test('EntityPage_EntityInBetween_SaysWhatItConnects', async () => {
  // Arrange
  const between = { ...order, name: 'Order product', connects: ['Order', 'Product'] }

  // Act
  await open({ respond: answer(between) })

  // Assert
  await expect.element(page.getByText('Connects Order and Product')).toBeVisible()
})

const basedOnContact = {
  ...order,
  basedOn: { id: 'c', name: 'Contact' },
  bases: [{ id: 'c', name: 'Contact', fields: [], relationships: [] }],
}

test('EntityPage_BasedOnAnother_SaysSoWithALink', async () => {
  // Arrange
  const view = await open({ at: 'fields', respond: answer(basedOnContact) })
  await expect.element(page.getByText('Based on Contact', { exact: true })).toBeVisible()

  // Act
  await page.getByRole('link', { name: 'Contact', exact: true }).click()

  // Assert
  await expect.poll(() => view.router.state.location.pathname).toBe('/entities/c/fields')
})

test.each([
  [['Person'], 'Base of Person'],
  [['Person', 'Supplier'], 'Base of Person and Supplier'],
  [['A', 'B', 'C'], 'Base of A, B and C'],
])('EntityPage_BaseOfOthers_%j_LinksEachOfThem', async (names, line) => {
  // Arrange
  const derived = names.map((name) => ({ id: name.toLowerCase(), name }))

  // Act
  await open({ respond: answer({ ...order, derived }) })

  // Assert
  await expect.element(page.getByText(line, { exact: true })).toBeVisible()
  for (const { id, name } of derived) {
    await expect
      .element(page.getByRole('link', { name, exact: true }))
      .toHaveAttribute('href', `/entities/${id}/fields`)
  }
})

test('EntityPage_BaseThatCannotBeLoaded_SaysThatSomethingIsMissing', async () => {
  // Arrange
  const basedOn = { id: 'c', name: '' }

  // Act
  await open({ respond: answer({ ...order, basedOn, basesIncomplete: true }), isViewOnly: true })

  // Assert
  const note = 'Some fields and relationships from a base are missing.'
  await expect.element(page.getByText(note)).toBeVisible()
  await expect.element(heading('Order')).toBeVisible()
  expect(page.getByText(/Based on/).query()).toBeNull()
})

test('EntityPage_WithoutBases_SaysNothingAboutThem', async () => {
  // Act
  await open()

  // Assert
  await expect.element(heading('Order')).toBeVisible()
  expect(page.getByText(/Based on|Base of|are missing/).query()).toBeNull()
})
