import { useEffect, useState } from 'react'
import { createMemoryRouter, RouterProvider } from 'react-router'
import { beforeEach, expect, test, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'

import '@/shared/styles/global.css'
import { generateSchemaName } from '@/shared/blueprints/schemaName'
import { createApiClient } from '@/shared/http/apiClient'
import { errorToastBehavior } from '@/shared/mediator/errorToastBehavior'
import { Mediator } from '@/shared/mediator/mediator'
import { renderWithServices, testServices } from '@/shared/testing/services'

import { EntityPage, registerEntity } from '.'
import type { SavedField } from './fieldDraft'
import { baseOf, contact, savedField, savedFields } from './fieldSamples'
import { fieldTypeNames, fieldTypes } from './fieldTypes'
import { relationship } from './relationshipSamples'

type Server = {
  fields: SavedField[]
  eTag: string
  name?: string
  held?: Promise<void>
  retiredFieldPaths?: string[]
  bases?: Base[]
  basesIncomplete?: boolean
  derived?: { id: string; name: string }[]
}
type Base = ReturnType<typeof baseOf>
type Save = (body: { fields: SavedField[] }) => Response | Promise<Response>

function entity(server: Server) {
  const { fields, eTag, name = 'Order', retiredFieldPaths } = server
  const { bases = [], basesIncomplete = false, derived = [] } = server

  return {
    bases,
    basesIncomplete,
    derived,
    id: 'o',
    eTag,
    schemaName: 'order',
    name,
    description: 'What a customer asked us to deliver',
    tags: ['sales'],
    baseOnly: false,
    fieldCount: fields.length,
    retiredFieldPaths,
    basedOn: null,
    fields,
    relationships: [],
    connects: [],
  }
}

// The fields as the server answers them, each with the schema name that it generated.
function stored(fields: SavedField[]): SavedField[] {
  return fields.map((field) => ({
    ...field,
    schemaName: field.schemaName ?? generateSchemaName(field.name)!,
    fields: field.fields && stored(field.fields),
  }))
}

const problem = (status: number, body: object) => () => Response.json(body, { status })
const conflict = problem(409, { errorCode: 'CONFLICT', detail: 'Changed.' })

type Options = {
  fields?: SavedField[]
  save?: Save
  isViewOnly?: boolean
  at?: string
  retiredFieldPaths?: string[]
  bases?: Base[]
  derived?: { id: string; name: string }[]
}

async function open(options: Options = {}) {
  const { fields = savedFields, isViewOnly = false, at = 'fields' } = options
  const { retiredFieldPaths, bases, derived } = options
  const server = { current: { fields, eTag: '7', retiredFieldPaths, bases, derived } as Server }
  const {
    save = (body) =>
      Response.json(entity({ ...server.current, fields: stored(body.fields), eTag: '8' })),
  } = options
  const fetch = vi.fn<typeof globalThis.fetch>(async (_, init) => {
    if (init?.method === 'PUT') {
      return save(JSON.parse(String(init.body)))
    }

    await server.current.held

    return Response.json(entity(server.current))
  })
  const notifier = { error: vi.fn(), success: vi.fn() }
  const mediator = new Mediator([errorToastBehavior(notifier)])
  registerEntity(mediator, { bff: createApiClient({ fetch }) })
  const services = testServices({ mediator, notifier, getTenant: () => 'acme' })
  const onChanged = vi.fn()
  const access = { lose: () => {} }
  function Page() {
    const [isOnlyViewing, setOnlyViewing] = useState(isViewOnly)
    useEffect(() => {
      access.lose = () => setOnlyViewing(true)
    }, [])

    return (
      <EntityPage
        tenant="acme"
        listPath="/entities"
        isViewOnly={isOnlyViewing}
        onChanged={onChanged}
        onDeleted={vi.fn()}
      />
    )
  }
  const router = createMemoryRouter(
    [
      { path: '/entities', element: <p>The list</p> },
      { path: '/entities/:id/:section?', element: <Page /> },
    ],
    { initialEntries: [`/entities/o/${at}`] },
  )
  // As high as the screen and scrolling, like the main part of the app.
  await renderWithServices(
    <div style={{ height: '100vh', overflowY: 'auto' }}>
      <RouterProvider router={router} />
    </div>,
    services,
  )
  const puts = () => fetch.mock.calls.filter(([, init]) => init?.method === 'PUT')
  const sent = () => JSON.parse(String(puts().at(-1)?.[1]?.body))

  return { server, router, notifier, onChanged, puts, sent, access }
}

const button = (label: string) => page.getByRole('button', { name: label, exact: true })
const link = (label: string) => page.getByRole('link', { name: label, exact: true })
const heading = (label: string | RegExp) => page.getByRole('heading', { name: label })
const text = (value: string | RegExp) => page.getByText(value, { exact: true })
const dialog = () => page.getByRole('dialog')
const inDialog = (label: string) => dialog().getByRole('button', { name: label, exact: true })
const nameBox = () => dialog().getByRole('textbox', { name: 'Name', exact: true })
const type = (label: string) => dialog().getByRole('radio', { name: new RegExp(`^${label}`) })
const row = (name: string) => page.getByRole('listitem', { name, exact: true })
const rowNames = () =>
  Array.from(document.querySelectorAll('li[aria-label]'), (item) => item.getAttribute('aria-label'))
const search = () => page.getByRole('textbox', { name: 'Find a field' })
const save = () => button('Save changes')

async function add(name: string, kind = 'Text', opener = 'Add field') {
  await button(opener).click()
  await nameBox().fill(name)
  await type(kind).click()
  await inDialog('Add to the list').click()
  await expect.element(dialog()).not.toBeInTheDocument()
}

async function rename(name: string, next: string) {
  await button(`Edit ${name}`).click()
  await nameBox().fill(next)
  await inDialog('Update in the list').click()
}

const many = Array.from({ length: 12 }, (_, index) => savedField(`Item ${index + 1}`))

beforeEach(async () => {
  await page.viewport(1024, 800)
})

test('FieldList_Rows_ShowNameSchemaNameTypeAndDescriptionInSavedOrder', async () => {
  // Act
  await open()

  // Assert
  await expect.element(row('Number')).toMatchTextContent(/Number/)
  await expect.element(row('Number')).toMatchTextContent(/number/)
  await expect.element(row('Number')).toMatchTextContent(/ID or code/)
  await expect.element(row('Number')).toMatchTextContent(/On the invoice/)
  expect(rowNames()).toEqual(['Number', 'Total', 'Delivery'])
})

test('FieldList_Group_OpensAndClosesAndOffersToAddToIt', async () => {
  // Arrange
  await open()
  const toggle = button('Fields in Delivery')
  await expect.element(toggle).toHaveAttribute('aria-expanded', 'false')
  expect(row('Street').query()).toBeNull()

  // Act
  await toggle.click()

  // Assert
  await expect.element(row('Street')).toBeVisible()
  await expect.element(button('Add field to Delivery')).toBeVisible()
  await toggle.click()
  await expect.element(row('Street')).not.toBeInTheDocument()
})

test('FieldList_MoveWithTheMouseAndKeyboard_ReordersTheLevelAndKeepsTheFocus', async () => {
  // Arrange
  await open()
  await expect.element(button('Move Number up')).toHaveAttribute('aria-disabled', 'true')

  // Act
  await button('Move Total up').click()

  // Assert
  expect(rowNames()).toEqual(['Total', 'Number', 'Delivery'])
  button('Move Total down').element().focus()
  await userEvent.keyboard('{Enter}')
  expect(rowNames()).toEqual(['Number', 'Total', 'Delivery'])
  await userEvent.keyboard('{Enter}')
  expect(rowNames()).toEqual(['Number', 'Delivery', 'Total'])
  await expect.element(button('Move Total down')).toHaveFocus()
})

test('FieldList_Unsaved_TagsRowsNewAndChanged', async () => {
  // Arrange
  await open()

  // Act
  await rename('Total', 'Sum')
  await add('Notes')

  // Assert
  await expect.element(row('Sum').getByText('Changed', { exact: true })).toBeVisible()
  await expect.element(row('Notes').getByText('New', { exact: true })).toBeVisible()
  await expect.element(text('Not saved yet: 1 field added, 1 changed')).toBeVisible()
})

test.each([
  [10, false],
  [11, true],
])('LongList_With%sFields_Counts%s', async (count, isLong) => {
  // Act
  await open({ fields: many.slice(0, count) })

  // Assert
  await expect.element(row('Item 1')).toBeVisible()
  expect(search().query() !== null).toBe(isLong)
  expect(text(`${count} fields`).query() !== null).toBe(isLong)
})

test('FindAField_ByNameOrSchemaName_OpensBranchesAndHidesMoving', async () => {
  // Arrange
  await open({ fields: [...savedFields, ...many] })

  // Act
  await search().fill('city')

  // Assert
  await expect.element(row('City')).toBeVisible()
  expect(rowNames()).toEqual(['Delivery', 'City'])
  expect(page.getByRole('button', { name: /^Move/ }).query()).toBeNull()
})

test('FindAField_WithoutAMatch_SaysSoAndClears', async () => {
  // Arrange
  await open({ fields: many })
  await search().fill('zzz')
  await expect.element(heading('Nothing matches “zzz”')).toBeVisible()

  // Act
  await button('Clear search').click()

  // Assert
  await expect.element(row('Item 12')).toBeVisible()
  await expect.element(search()).toHaveValue('')
})

test('LongList_Scrolled_ShowsTheEntityAndKeepsTheSearch', async () => {
  // Arrange
  await page.viewport(1024, 500)
  await open({ fields: many })
  await expect.element(search()).toBeVisible()
  expect(document.querySelector('[data-stuck]')).toBeNull()

  // Act
  row('Item 12').element().scrollIntoView()

  // Assert
  await expect.poll(() => document.querySelector('[data-stuck]')).not.toBeNull()
  await expect.element(page.getByText('Order /')).toBeInViewport()
  await expect.element(search()).toBeInViewport()
  await expect.element(button('Add field')).toBeInViewport()
})

// A busy browser can deliver what it saw before and after a scroll in one call.
test('LongList_TwoReportsAtOnce_FollowsTheLatest', async () => {
  // Arrange
  class Batched {
    private report: IntersectionObserverCallback
    constructor(report: IntersectionObserverCallback) {
      this.report = report
    }
    observe() {
      const entries = [{ isIntersecting: true }, { isIntersecting: false }]
      this.report(entries as IntersectionObserverEntry[], this as unknown as IntersectionObserver)
    }
    disconnect() {}
  }
  vi.stubGlobal('IntersectionObserver', Batched)

  // Act
  await open({ fields: many })

  // Assert
  await expect.poll(() => document.querySelector('[data-stuck]')).not.toBeNull()
  vi.unstubAllGlobals()
})

test('AddField_Popup_HasNameTypeDescriptionAndSchemaName', async () => {
  // Arrange
  await open()

  // Act
  await button('Add field').click()
  await nameBox().fill('Delivery date')

  // Assert
  await expect.element(dialog().getByText('Schema name: deliveryDate')).toBeVisible()
  await expect.element(dialog().getByRole('textbox', { name: 'Description' })).toBeVisible()
  await expect.element(type('Text')).toBeChecked()
  await expect
    .element(dialog())
    .toHaveAccessibleDescription(
      'A field is one thing you want to know about each order. Choose the type carefully: it cannot be changed after you save.',
    )
})

test.each(fieldTypeNames)('AddField_%s_HasItsLabelExplanationAndRow', async (name) => {
  // Arrange
  const { label, explanation } = fieldTypes[name]
  await open({ fields: [] })
  await button('Add field').click()
  await expect.element(dialog().getByText(explanation)).toBeVisible()
  expect(
    dialog().getByText(explanation).element().closest('label')?.querySelector('svg'),
  ).not.toBeNull()
  await nameBox().fill('Thing')

  // Act
  await type(label).click()
  await inDialog('Add to the list').click()

  // Assert
  await expect.element(row('Thing')).toMatchTextContent(new RegExp(label))
})

test('EditField_Saved_ShowsTypeAndSchemaNameWithTheReason', async () => {
  // Arrange
  await open()

  // Act
  await button('Edit Total').click()

  // Assert
  await expect.element(dialog().getByText('Schema name: total')).toBeVisible()
  await expect
    .element(
      dialog().getByText(
        'The schema name stays the same once a field is saved, because stored data uses it.',
      ),
    )
    .toBeVisible()
  await expect
    .element(dialog().getByText(/^The type stays the same once a field is saved/))
    .toBeVisible()
  expect(dialog().getByRole('radio').query()).toBeNull()
  await expect.element(inDialog('Update in the list')).toBeVisible()
})

test('EditField_Popup_ChangesOnlyTheDraft', async () => {
  // Arrange
  const view = await open()

  // Act
  await rename('Total', 'Sum')

  // Assert
  await expect.element(row('Sum')).toBeVisible()
  expect(view.puts()).toHaveLength(0)
  await button('Edit Sum').click()
  await inDialog('Cancel').click()
  await expect.element(row('Sum')).toBeVisible()
})

test.each([
  ['', 'Name is required.'],
  ['a', 'Name must be at least 2 characters.'],
])('FieldPopup_Name%s_SaysWhatIsWrong', async (typed, message) => {
  // Arrange
  await open()
  await button('Add field').click()
  await nameBox().fill(typed)

  // Act
  await inDialog('Add to the list').click()

  // Assert
  await expect.element(nameBox()).toHaveAccessibleDescription(message)
})

test('FieldPopup_NameWithOtherLetters_NeedsATypedSchemaName', async () => {
  // Arrange
  const view = await open()
  await button('Add field').click()
  await nameBox().fill('Zamówienie')
  const schemaName = dialog().getByRole('textbox', { name: 'Schema name' })
  await inDialog('Add to the list').click()
  await expect.element(schemaName).toHaveAccessibleDescription(/Schema name is required\./)

  // Act
  await schemaName.fill('order2')
  await inDialog('Add to the list').click()
  await save().click()

  // Assert
  await expect.poll(view.puts).toHaveLength(1)
  expect(view.sent().fields.at(-1)).toEqual({
    schemaName: 'order2',
    name: 'Zamówienie',
    type: 'String',
  })
})

test('FieldPopup_EditTheSchemaName_SendsIt', async () => {
  // Arrange
  const view = await open()
  await button('Add field').click()
  await nameBox().fill('Notes')
  await inDialog('Edit schema name').click()
  await dialog().getByRole('textbox', { name: 'Schema name' }).fill('remarks')
  await inDialog('Add to the list').click()

  // Act
  await save().click()

  // Assert
  await expect.poll(view.puts).toHaveLength(1)
  expect(view.sent().fields.at(-1).schemaName).toBe('remarks')
})

test('AddField_NameOfARemovedOne_GetsANumberedSchemaName', async () => {
  // Arrange
  const view = await open()
  await button('Edit Total').click()
  await inDialog('Remove field').click()
  await inDialog('Remove field').click()
  await button('Add field').click()
  await nameBox().fill('Total')
  await expect.element(dialog().getByText('Schema name: total2')).toBeVisible()
  await inDialog('Add to the list').click()

  // Act
  await save().click()

  // Assert
  await expect.poll(view.puts).toHaveLength(1)
  expect(view.sent().fields.at(-1).schemaName).toBe('total2')
})

test('Group_WithoutFields_IsNamedOnSaveAndNothingIsSent', async () => {
  // Arrange
  const view = await open()
  await add('Extra', 'Group of fields')

  // Act
  await save().click()

  // Assert
  await expect.element(text('Add at least one field to this group.')).toBeVisible()
  expect(view.puts()).toHaveLength(0)
  await add('Inner', 'Text', 'Add field to Extra')
  expect(text('Add at least one field to this group.').query()).toBeNull()
  await save().click()
  await expect.poll(view.puts).toHaveLength(1)
  expect(view.sent().fields.at(-1)).toEqual({
    name: 'Extra',
    type: 'Object',
    fields: [{ name: 'Inner', type: 'String' }],
  })
  await expect.poll(() => view.notifier.success.mock.calls).toHaveLength(1)
  await expect.element(save()).not.toBeInTheDocument()
})

test('Nesting_ToFiveLevels_HidesGroupAndListOnTheLastOne', async () => {
  // Arrange
  await open({ fields: [] })
  await add('Level1', 'Group of fields')
  await add('Level2', 'List of items', 'Add field to Level1')
  await button('Fields in Level2').click()
  await button('Fields in Level2').click()
  await add('Level3', 'Group of fields', 'Add field to Level2')
  await add('Level4', 'Group of fields', 'Add field to Level3')

  // Act
  await button('Add field to Level4').click()

  // Assert
  await expect.element(type('Text')).toBeVisible()
  expect(type('Group of fields').query()).toBeNull()
  expect(type('List of items').query()).toBeNull()
  expect(dialog().getByRole('radio').elements()).toHaveLength(6)
})

test('SaveBar_Discard_AsksFirstAndThenDropsTheChanges', async () => {
  // Arrange
  await open()
  await add('Notes')
  await button('Discard').click()
  await expect.element(heading('Discard changes?')).toBeVisible()
  await inDialog('Keep editing').click()
  await expect.element(row('Notes')).toBeVisible()

  // Act
  await button('Discard').click()
  await inDialog('Discard changes').click()

  // Assert
  await expect.element(row('Notes')).not.toBeInTheDocument()
  expect(save().query()).toBeNull()
})

test('RemoveField_Saved_AsksAndSaysWhatGoes', async () => {
  // Arrange
  await open()
  await button('Edit Total').click()
  await inDialog('Remove field').click()
  await expect.element(heading('Remove Total?')).toBeVisible()
  await expect
    .element(dialog())
    .toHaveAccessibleDescription(
      'Total disappears from Order and from every projection that uses it. If you add a field called Total again later, it starts empty.',
    )
  await inDialog('Keep field').click()
  await expect.element(heading('Edit field')).toBeVisible()
  await inDialog('Remove field').click()

  // Act
  await inDialog('Remove field').click()

  // Assert
  await expect.element(row('Total')).not.toBeInTheDocument()
  await expect.element(text('Not saved yet: 1 field removed')).toBeVisible()
})

test('RemoveField_Unsaved_GoesAtOnce', async () => {
  // Arrange
  await open()
  await add('Notes')
  await button('Edit Notes').click()

  // Act
  await inDialog('Remove field').click()

  // Assert
  await expect.element(row('Notes')).not.toBeInTheDocument()
  await expect.element(dialog()).not.toBeInTheDocument()
})

test('SaveChanges_Draft_SendsTheWholeTreeAndConfirms', async () => {
  // Arrange
  const view = await open()
  await rename('Total', 'Sum')

  // Act
  await save().click()

  // Assert
  await expect.element(row('Sum')).toBeVisible()
  await expect.poll(() => view.onChanged).toHaveBeenCalled()
  expect(view.sent()).toEqual({
    eTag: '7',
    name: 'Order',
    description: 'What a customer asked us to deliver',
    tags: ['sales'],
    baseOnly: false,
    fields: [
      { schemaName: 'number', name: 'Number', type: 'Identifier', description: 'On the invoice' },
      { schemaName: 'total', name: 'Sum', type: 'Number' },
      {
        schemaName: 'delivery',
        name: 'Delivery',
        type: 'Object',
        fields: [
          { schemaName: 'street', name: 'Street', type: 'String' },
          { schemaName: 'city', name: 'City', type: 'String' },
        ],
      },
    ],
  })
  expect(view.notifier.success).toHaveBeenCalledWith('Changes saved', undefined)
  await expect.element(save()).not.toBeInTheDocument()
})

test('SaveChanges_Slow_LocksAndOffersCancel', async () => {
  // Arrange
  await open({ save: () => new Promise<Response>(() => {}) })
  await add('Notes')
  vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout', 'Date'] })
  await save().click()
  await expect.element(button('Edit Total')).toBeDisabled()
  await expect.element(button('Discard')).toBeDisabled()

  // Act
  await vi.advanceTimersByTimeAsync(4000)

  // Assert
  await expect.element(button('Cancel')).toBeVisible()
  await expect.element(page.getByText(/the changes may still be saved/)).toBeVisible()
  await vi.advanceTimersByTimeAsync(500)
  vi.useRealTimers()
  await button('Cancel').click()
  await expect.element(button('Edit Total')).toBeEnabled()
  await expect.element(row('Notes')).toBeVisible()
})

test('SaveChanges_RejectedNestedField_SaysWhyOnItAndOpensTheBranch', async () => {
  // Arrange
  const errors = { 'fields[2].fields[1]': ['City is taken.'] }
  const view = await open({ save: problem(400, { errorCode: 'VALIDATION', errors }) })
  await rename('Total', 'Sum')

  // Act
  await save().click()

  // Assert
  await expect.element(row('City').getByText('City is taken.')).toBeVisible()
  expect(view.notifier.error).not.toHaveBeenCalled()
  await button('Edit City').click()
  await expect.element(dialog().getByText('City is taken.')).toBeVisible()
  await nameBox().fill('Town')
  await inDialog('Update in the list').click()
  expect(text('City is taken.').query()).toBeNull()
})

test('SaveChanges_RejectedName_SaysWhyAtTheNameInput', async () => {
  // Arrange
  const errors = { 'Fields[1].DisplayName': ['Too long.'], DisplayName: ['Odd name.'] }
  await open({ save: problem(400, { errorCode: 'VALIDATION', errors }) })
  await rename('Total', 'Sum')

  // Act
  await save().click()

  // Assert
  await expect.element(text('Odd name.')).toBeVisible()
  await button('Edit Sum').click()
  await expect.element(nameBox()).toHaveAccessibleDescription('Too long.')
})

test('SaveChanges_Conflict_OffersTheLatestAndKeepsTheDraft', async () => {
  // Arrange
  let isStale = true
  const saved: Save = (body) => Response.json(entity({ fields: body.fields, eTag: '10' }))
  const view = await open({ save: (body) => (isStale ? conflict() : saved(body)) })
  await rename('Total', 'Sum')
  await rename('Number', 'Reference')
  await add('Notes')
  view.server.current = {
    fields: [savedFields[0], savedFields[2], savedField('Theirs')],
    eTag: '9',
  }
  await save().click()
  await expect.element(text('Not saved.')).toBeVisible()
  await expect.element(save()).toHaveAttribute('aria-disabled', 'true')
  expect(view.notifier.error).not.toHaveBeenCalled()
  isStale = false

  // Act
  await button('Load latest').click()

  // Assert
  await expect.element(row('Theirs')).toBeVisible()
  expect(rowNames()).toEqual(['Reference', 'Delivery', 'Notes', 'Theirs'])
  await expect
    .element(page.getByText('Someone else removed Sum, so your changes to it were left out.'))
    .toBeVisible()
  await save().click()
  await expect.poll(view.puts).toHaveLength(2)
  expect(view.sent().eTag).toBe('9')
})

test('LoadLatest_EditedWhileItLoads_KeepsTheEdit', async () => {
  // Arrange
  const view = await open({ save: conflict })
  await rename('Total', 'Sum')
  view.server.current = { fields: [...savedFields, savedField('Theirs')], eTag: '9' }
  await save().click()
  let arrive = () => {}
  const held = new Promise<void>((resolve) => {
    arrive = resolve
  })
  view.server.current = { ...view.server.current, held }
  await button('Load latest').click()

  // Act
  await rename('Number', 'Reference')
  arrive()

  // Assert
  await expect.element(row('Theirs')).toBeVisible()
  expect(rowNames()).toEqual(['Reference', 'Sum', 'Delivery', 'Theirs'])
})

test('Leaving_WithUnsavedFields_AsksButNotBetweenSections', async () => {
  // Arrange
  const { router } = await open()
  await add('Notes')
  await link('Relationships').click()
  await expect.element(heading('Connect Order to other entities')).toBeVisible()
  await link('Fields').click()
  await expect.element(row('Notes')).toBeVisible()

  // Act
  await link('Entities').click()

  // Assert
  await expect.element(heading('Leave without saving?')).toBeVisible()
  expect(router.state.location.pathname).toBe('/entities/o/fields')
  await inDialog('Keep editing').click()
  await expect.element(row('Notes')).toBeVisible()
  await link('Entities').click()
  await inDialog('Discard changes').click()
  await expect.element(text('The list')).toBeVisible()
})

test('Settings_SavedWhileFieldsAreUnsaved_KeepsBoth', async () => {
  // Arrange
  let latest = { fields: savedFields, eTag: '7', name: 'Order' }
  const view = await open({
    save: (body) => {
      latest = { fields: savedFields, eTag: '8', name: 'Purchase' }
      return body.fields
        ? Response.json(entity({ ...latest, fields: body.fields }))
        : Response.json(entity(latest))
    },
  })
  await add('Notes')
  await link('Settings').click()
  await page.getByRole('textbox', { name: 'Name', exact: true }).fill('Purchase')
  await save().click()
  await expect.element(heading('Purchase')).toBeVisible()

  // Act
  await link('Fields').click()
  await save().click()

  // Assert
  await expect.poll(view.puts).toHaveLength(2)
  expect(view.sent()).toMatchObject({ eTag: '8', name: 'Purchase' })
  expect(view.sent().fields.at(-1)).toEqual({ name: 'Notes', type: 'String' })
})

test('Settings_UnsavedAndSwitchingSections_StillAsks', async () => {
  // Arrange
  await open()
  await add('Notes')
  await link('Settings').click()
  await page.getByRole('textbox', { name: 'Name', exact: true }).fill('Purchase')

  // Act
  await link('Fields').click()

  // Assert
  await expect.element(heading('Leave without saving?')).toBeVisible()
  await inDialog('Discard changes').click()
  await expect.element(row('Notes')).toBeVisible()
})

test('NoFields_Offered_ToAddTheFirstOne', async () => {
  // Act
  await open({ fields: [] })

  // Assert
  await expect
    .element(page.getByRole('heading', { name: 'Add the first field', level: 2 }))
    .toBeVisible()
  expect(page.getByRole('heading', { level: 1 }).elements()).toHaveLength(1)
  await expect
    .element(
      text(
        'Fields hold what you want to know about each order, such as its number, date and total.',
      ),
    )
    .toBeVisible()
  await expect.element(button('Add field')).toBeVisible()
})

test('ViewOnly_Fields_CanBeReadAndNothingChanged', async () => {
  // Arrange
  await open({ isViewOnly: true })
  await button('Fields in Delivery').click()
  expect(page.getByRole('button', { name: /^(Add|Move|Edit)/ }).query()).toBeNull()

  // Act
  await button('View Total').click()

  // Assert
  await expect.element(heading('Total')).toBeVisible()
  await expect.element(dialog().getByText('total', { exact: true })).toBeVisible()
  expect(dialog().getByRole('textbox').query()).toBeNull()
  expect(dialog().getByRole('button').elements()).toHaveLength(2)
  await dialog().getByRole('button', { name: 'Close' }).first().click()
  await expect.element(dialog()).not.toBeInTheDocument()
})

test('ViewOnly_WithoutFields_DoesNotOfferToAddOne', async () => {
  // Act
  await open({ fields: [], isViewOnly: true })

  // Assert
  await expect.element(heading('No fields yet')).toBeVisible()
  expect(page.getByRole('button').query()).toBeNull()
})

test('ViewOnly_WithUnsavedFields_DoesNotOfferToSaveThem', async () => {
  // Arrange
  const view = await open({ fields: many })
  await add('Notes')
  await expect.element(save()).toBeVisible()

  // Act
  view.access.lose()

  // Assert
  await expect.element(save()).not.toBeInTheDocument()
  await expect.element(button('Discard')).toBeVisible()
  search().element().focus()
  await userEvent.keyboard('{Enter}')
  expect(view.puts()).toHaveLength(0)
  await button('View Notes').click()
  await expect.element(dialog().getByText('notes', { exact: true })).toBeVisible()
})

test('ViewOnly_WhileAddingAField_ClosesThePopup', async () => {
  // Arrange
  const view = await open()
  await button('Add field').click()
  await expect.element(dialog()).toBeVisible()

  // Act
  view.access.lose()

  // Assert
  await expect.element(dialog()).not.toBeInTheDocument()
})

test('RemoveField_Asked_MovesTheFocusThereAndBack', async () => {
  // Arrange
  await open()
  await button('Edit Total').click()

  // Act
  await inDialog('Remove field').click()

  // Assert
  await expect.element(inDialog('Keep field')).toHaveFocus()
  await inDialog('Keep field').click()
  await expect.element(inDialog('Remove field')).toHaveFocus()
})

test('RemoveField_EscapeInTheQuestion_GoesBackWithWhatWasTyped', async () => {
  // Arrange
  await open()
  await button('Edit Total').click()
  await nameBox().fill('Sum')
  await inDialog('Remove field').click()

  // Act
  await userEvent.keyboard('{Escape}')

  // Assert
  await expect.element(nameBox()).toHaveValue('Sum')
  await expect.element(inDialog('Remove field')).toHaveFocus()
})

test.each(['light', 'dark'])('Fields_Phone%s_FitsAndHasNoMoveButtons', async (theme) => {
  // Arrange
  await page.viewport(390, 700)
  document.documentElement.classList.toggle('dark', theme === 'dark')
  const long = savedField('x'.repeat(128), 'String', { description: 'y'.repeat(200) })

  // Act
  await open({ fields: [long, ...many] })
  await add('Notes')

  // Assert
  await expect.element(save()).toBeInViewport()
  expect(page.getByRole('button', { name: /^Move/ }).query()).toBeNull()
  await expect.element(row('Item 1')).toMatchTextContent(/Text/)
  await button('Add field').click()
  await expect.element(dialog()).toBeVisible()
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(390)
  document.documentElement.classList.remove('dark')
})

test('SaveChanges_AgainAfterAFailureWhileSearching_KeepsTheSearch', async () => {
  // Arrange
  let isFirst = true
  const pending = () => new Promise<Response>(() => {})
  const view = await open({
    fields: many,
    save: () => {
      const answer = isFirst ? problem(500, {})() : pending()
      isFirst = false
      return answer
    },
  })
  await rename('Item 12', 'Last item')
  await save().click()
  await expect.poll(() => view.notifier.error).toHaveBeenCalled()
  await search().fill('item')

  // Act
  await save().click()

  // Assert
  await expect.poll(view.puts).toHaveLength(2)
  await expect.element(search()).toHaveValue('item')
})

test.each([
  ['RowIsRemoved', savedFields, 'Edit Notes'],
  ['FirstFieldIsAdded', [], undefined],
])('PopupClosed_%s_FocusesAddField', async (_, fields, edit) => {
  // Arrange
  await open({ fields })
  await add('Notes')

  // Act
  if (edit) {
    await button(edit).click()
    await inDialog('Remove field').click()
  }

  // Assert
  await expect.element(button('Add field')).toHaveFocus()
})

test('AddField_NameRetiredByAnEarlierSave_IsNumberedPastIt', async () => {
  // Arrange
  const view = await open({ retiredFieldPaths: ['notes'] })
  await add('Notes')

  // Act
  await save().click()

  // Assert
  await expect.poll(view.puts).toHaveLength(1)
  expect(view.sent().fields.at(-1)).toMatchObject({ name: 'Notes', schemaName: 'notes2' })
})

const party = baseOf('y', 'Party', [savedField('Note')])
const own = [savedField('Job title')]
const tagOf = (name: string) => row(name).getByText(/^From /)
const changedOn = (kind: string, base: string) =>
  text(`${kind} from ${base} are changed on ${base}.`)

test('FieldsSection_Inherited_ShowsThemAfterOwnOnesWithTheirBaseAndNoButtons', async () => {
  // Act
  await open({ fields: own, bases: [contact] })

  // Assert
  await expect.element(tagOf('Email')).toHaveTextContent('From Contact')
  expect(rowNames()).toEqual(['Job title', 'Name', 'Email', 'Address'])
  await expect.element(button('Edit Job title')).toBeVisible()
  expect(row('Email').getByRole('button').query()).toBeNull()
  expect(
    row('Job title')
      .getByText(/^From /)
      .query(),
  ).toBeNull()
})

test('FieldsSection_InheritedGroup_OpensWithNothingToAddOrChange', async () => {
  // Arrange
  await open({ fields: own, bases: [contact] })

  // Act
  await button('Fields in Address').click()

  // Assert
  await expect.element(row('Street')).toBeVisible()
  expect(button('Add field to Address').query()).toBeNull()
  expect(
    row('Address')
      .getByRole('button', { name: /^(Edit|Move)/ })
      .query(),
  ).toBeNull()
})

test('FieldsSection_Inherited_SaysWhereTheyAreChangedAndLeadsThere', async () => {
  // Arrange
  const view = await open({ fields: own, bases: [contact] })
  await expect.element(changedOn('Fields', 'Contact')).toBeVisible()

  // Act
  await changedOn('Fields', 'Contact').getByRole('link', { name: 'Contact' }).click()

  // Assert
  await expect.poll(() => view.router.state.location.pathname).toBe('/entities/c/fields')
})

test('FieldsSection_SeveralLevels_ShowsTheNearestBaseFirst', async () => {
  // Arrange
  const empty = baseOf('e', 'Thing')

  // Act
  await open({ fields: own, bases: [contact, empty, party] })

  // Assert
  await expect.element(tagOf('Note')).toHaveTextContent('From Party')
  expect(rowNames()).toEqual(['Job title', 'Name', 'Email', 'Address', 'Note'])
  await expect.element(changedOn('Fields', 'Party')).toBeVisible()
  expect(changedOn('Fields', 'Thing').query()).toBeNull()
})

test('FieldsSection_OnlyInherited_ShowsThemInPlaceOfTheFirstStep', async () => {
  // Act
  await open({ fields: [], bases: [contact] })

  // Assert
  await expect.element(row('Email')).toBeVisible()
  expect(heading('Add the first field').query()).toBeNull()
  await expect.element(button('Add field')).toBeVisible()
})

test('FieldsSection_ManyWithInherited_SearchesAndCountsBoth', async () => {
  // Arrange
  await open({ fields: many.slice(0, 8), bases: [contact] })
  await expect.element(text('11 fields')).toBeVisible()

  // Act
  await search().fill('email')

  // Assert
  await expect.poll(rowNames).toEqual(['Email'])
  await search().fill('nothing like it')
  await expect.element(button('Clear search')).toBeVisible()
})

test('FieldsSection_InheritedWithChanges_SavesOwnFieldsOnly', async () => {
  // Arrange
  const view = await open({ fields: own, bases: [contact] })
  await add('Licence')
  expect(rowNames().slice(0, 2)).toEqual(['Job title', 'Licence'])
  await expect.element(button('Move Licence down')).toHaveAttribute('aria-disabled', 'true')

  // Act
  await save().click()

  // Assert
  await expect.poll(() => view.puts().length).toBe(1)
  const names = view.sent().fields.map((field: SavedField) => field.name)
  expect(names).toEqual(['Job title', 'Licence'])
})

test('FieldsSection_OwnFieldWithAnInheritedName_ShowsBoth', async () => {
  // Act
  await open({ fields: [savedField('Email')], bases: [contact] })
  await rename('Email', 'Email address')

  // Assert: a clash that was saved earlier does not stop changing the field.
  await expect.element(row('Email address')).toBeVisible()
  await expect.element(row('Email')).toBeVisible()
})

const taken = () => text('"Contact" already has a field with this schema name.')

test.each(['Email', 'EMAIL'])('FieldPopup_GeneratedNameOfABase_%s_IsRefused', async (typed) => {
  // Arrange
  await open({ fields: own, bases: [contact] })
  await button('Add field').click()

  // Act
  await nameBox().fill(typed)
  await inDialog('Add to the list').click()

  // Assert
  await expect.element(taken()).toBeVisible()
  await expect.element(nameBox()).toHaveAttribute('aria-invalid', 'true')
  await expect.element(dialog()).toBeVisible()
  expect(rowNames()).toEqual(['Job title', 'Name', 'Email', 'Address'])
})

test('FieldPopup_TypedSchemaNameOfAFurtherBase_IsRefusedUntilChanged', async () => {
  // Arrange
  await open({ fields: own, bases: [contact, party] })
  await button('Add field').click()
  await nameBox().fill('Remark')
  await button('Edit schema name').click()
  const schemaName = dialog().getByRole('textbox', { name: 'Schema name' })

  // Act
  await schemaName.fill('Note')

  // Assert
  await expect.element(text('"Party" already has a field with this schema name.')).toBeVisible()
  await schemaName.fill('remark')
  await inDialog('Add to the list').click()
  await expect.element(row('Remark')).toBeVisible()
})

test('FieldPopup_NoNameAndASchemaNameOfABase_SaysBothAtTheName', async () => {
  // Arrange
  await open({ fields: own, bases: [contact, party] })
  await button('Add field').click()
  await nameBox().fill('Remark')
  await button('Edit schema name').click()
  await dialog().getByRole('textbox', { name: 'Schema name' }).fill('Note')
  await nameBox().fill('')

  // Act
  await inDialog('Add to the list').click()

  // Assert
  await expect
    .element(nameBox())
    .toHaveAccessibleDescription(/Name is required.*"Party" already has a field/)
})

test('FieldPopup_InheritedNameInsideAGroup_IsAllowed', async () => {
  // Arrange
  const group = savedField('Delivery', 'Object', { fields: [savedField('City')] })
  await open({ fields: [group], bases: [contact] })
  await button('Fields in Delivery').click()

  // Act
  await add('Email', 'Text', 'Add field to Delivery')

  // Assert
  expect(rowNames()).toContain('Email')
  await expect.element(dialog()).not.toBeInTheDocument()
})

test('FieldPopup_RefusedByTheApiForAGeneratedName_SaysWhyAtTheName', async () => {
  // Arrange
  const why =
    '"Person", which is based on this entity, already has a field with the schema name "note".'
  const errors = { 'fields[1].schemaName': [why] }
  const refuse = problem(400, { errorCode: 'VALIDATION_ERROR', detail: 'Invalid.', errors })
  await open({ fields: own, save: refuse })
  await add('Note')
  await save().click()

  // Act
  await button('Edit Note').click()

  // Assert
  await expect.element(dialog().getByText(why)).toBeVisible()
  await expect.element(nameBox()).toHaveAttribute('aria-invalid', 'true')
})

const losers = [
  [['Person'], 'Person is based on Order and loses it too.'],
  [['Person', 'Supplier'], 'Person and Supplier are based on Order and lose it too.'],
  [['A', 'B', 'C'], 'A, B and C are based on Order and lose it too.'],
] as const

test.each(losers)('FieldPopup_RemovingWithDerived_SaysWhoLosesIt %j', async (names, warning) => {
  // Arrange
  const derived = names.map((name) => ({ id: name, name }))
  await open({ fields: own, derived })
  await button('Edit Job title').click()

  // Act
  await inDialog('Remove field').click()

  // Assert
  await expect.element(dialog().getByText(warning, { exact: false })).toBeVisible()
})

test('FieldsSection_ViewOnlyInherited_ShowsThemWithNothingToChange', async () => {
  // Act
  await open({ fields: own, bases: [contact], isViewOnly: true })

  // Assert
  await expect.element(tagOf('Email')).toBeVisible()
  expect(row('Email').getByRole('button').query()).toBeNull()
  await expect.element(button('View Job title')).toBeVisible()
})

test('FieldsSection_PhoneInherited_LeadsTheSecondLineWithTheType', async () => {
  // Arrange
  await page.viewport(390, 800)

  // Act
  await open({ fields: own, bases: [contact] })

  // Assert
  await expect.element(tagOf('Email')).toBeVisible()
  await expect.element(row('Email').getByText('Text', { exact: true })).toBeVisible()
  expect(row('Email').getByRole('button').query()).toBeNull()
})

test('FieldPopup_SchemaNameOfARelationship_IsNumberedAndRefusedWhenTyped', async () => {
  // Arrange
  const side = relationship({ schemaName: 'customerId' })
  await open({ bases: [baseOf('k', 'Party', [], [side])] })
  await button('Add field').click()
  await nameBox().fill('Customer id')
  await expect.element(dialog().getByText('Schema name: customerId2')).toBeVisible()
  await button('Edit schema name').click()

  // Act
  await dialog().getByRole('textbox', { name: 'Schema name' }).fill('customerId')
  await inDialog('Add to the list').click()

  // Assert
  await expect.element(text('A relationship already has this schema name.')).toBeVisible()
})
