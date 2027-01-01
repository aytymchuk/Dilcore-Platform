import { beforeEach, expect, test, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'

import '@/shared/styles/global.css'

import {
  button,
  dialog,
  heading,
  heldBack,
  input,
  openRelationships,
  pick,
  problem,
  relationship,
  rule,
  sampleEntity,
  type Server,
  side,
  text,
} from './relationshipSamples'
import { baseOf } from './fieldSamples'

const many = 'Each order can have many customers, and the other way round'
const onOrder = 'On Order it is called'
const theOrder = 'On Order customer, the order is called'
const theCustomer = 'On Order customer, the customer is called'
const onCustomer = 'On Customer it is called'
const entityName = () => dialog().getByRole('textbox', { name: 'Name of the entity in between' })
const next = () => button('Next')
const add = () => dialog().getByRole('button', { name: 'Add relationship' })

const creates: Server['change'] = () => Response.json({ id: 'n' })

function refused(index: number, errorCode: string, message = 'Refused.') {
  const errors = { [`references[${index}]`]: [message] }

  return () => Response.json({ errorCode, detail: message, errors }, { status: 409 })
}

beforeEach(async () => {
  await page.viewport(1024, 800)
  document.documentElement.classList.remove('dark')
})

type Options = Parameters<typeof openRelationships>[0]

async function openChoice(options: Options = {}, other = 'Customer', sentence = many) {
  const view = await openRelationships({
    ...options,
    server: { change: creates, ...options.server },
  })
  await button('Add relationship').click()
  await pick(other)
  await rule(sentence).click()

  return view
}

async function openNames(options: Options = {}) {
  const view = await openChoice(options)
  await next().click()

  return view
}

test('ConnectThroughEntity_Chosen_ExplainsTheEntityInBetween', async () => {
  // Act
  await openChoice()

  // Assert
  await expect.element(text('We will create an entity in between')).toBeVisible()
  await expect
    .element(
      text(
        'An order can have many customers and a customer can be in many orders, so something has to hold each pair.',
      ),
    )
    .toBeVisible()
  await expect
    .element(dialog())
    .toMatchTextContent(/Each order customer belongs to one order and one customer\./)
  await expect.element(entityName()).toHaveValue('Order customer')
  await expect.element(entityName()).toHaveAccessibleDescription(/Suggested/)
  await expect.element(dialog().getByText('Schema name: orderCustomer')).toBeVisible()
})

test('ConnectThroughEntity_Names_SuggestsFourThatCanBeChanged', async () => {
  // Act
  await openNames()

  // Assert
  await expect.element(heading('Add relationship to Order')).toBeVisible()
  await expect.element(text('Name both sides of the two relationships.')).toBeVisible()
  await expect.element(text(`${many}.`)).toBeVisible()
  await expect.element(text('Each customer can be in many orders.')).toBeVisible()
  await expect.element(input(onOrder, 'Name')).toHaveValue('Customers')
  await expect.element(input(theOrder, 'Name')).toHaveValue('Order')
  await expect.element(input(theCustomer, 'Name')).toHaveValue('Customer')
  await expect.element(input(onCustomer, 'Name')).toHaveValue('Orders')
  for (const schemaName of ['orderId', 'customerId', 'orderCustomerIds']) {
    await expect.element(dialog().getByText(`Schema name: ${schemaName}`).first()).toBeVisible()
  }
})

test('ConnectThroughEntity_Saved_CreatesTheEntityWithBothRelationships', async () => {
  // Arrange
  const view = await openNames()
  await input(theOrder, 'Name').fill('Sale')
  await input(onOrder, 'Description').fill(' Who buys ')

  // Act
  await add().click()

  // Assert
  await expect.element(dialog()).not.toBeInTheDocument()
  expect(view.path('POST')).toBe('/bff/workspaces/acme/entities')
  const side = { type: 'ManyToOne', description: '', reverseDescription: '' }
  expect(view.sent('POST')).toEqual({
    name: 'Order customer',
    schemaName: 'orderCustomer',
    description: '',
    baseOnly: false,
    basedOn: null,
    relationships: [
      {
        ...side,
        entityId: 'o',
        schemaName: '',
        name: 'Sale',
        reverseSchemaName: '',
        reverseName: 'Customers',
        reverseDescription: 'Who buys',
      },
      {
        ...side,
        entityId: 'c',
        schemaName: '',
        name: 'Customer',
        reverseSchemaName: '',
        reverseName: 'Orders',
      },
    ],
  })
})

test('ConnectThroughEntity_Saved_OffersToAddFieldsToTheNewEntity', async () => {
  // Arrange
  const view = await openNames()
  await add().click()
  await expect.element(dialog()).not.toBeInTheDocument()
  expect(view.notifier.success).toHaveBeenCalledWith(
    'Relationship added',
    'Add fields to Order customer, such as Quantity or Price.',
    expect.objectContaining({ label: 'Add fields' }),
  )
  expect(view.onChanged).toHaveBeenCalled()

  // Act
  view.notifier.success.mock.calls[0][2].onClick()

  // Assert
  await expect.poll(() => view.router.state.location.pathname).toBe('/entities/n/fields')
})

test('ConnectThroughEntity_AddFieldsWithUnsavedFields_AsksBeforeLeaving', async () => {
  // Arrange
  const view = await openRelationships({ at: 'fields', server: { change: creates } })
  await button('Add field').click()
  await dialog().getByRole('textbox', { name: 'Name', exact: true }).fill('Total')
  await dialog()
    .getByRole('radio', { name: /^Number/ })
    .click()
  await button('Add to the list').click()
  await page.getByRole('link', { name: 'Relationships' }).click()
  await button('Add relationship').click()
  await pick('Customer')
  await rule(many).click()
  await next().click()
  await add().click()
  await expect.element(dialog()).not.toBeInTheDocument()

  // Act
  view.notifier.success.mock.calls[0][2].onClick()

  // Assert
  await expect.element(heading('Leave without saving?')).toBeVisible()
  expect(view.router.state.location.pathname).toBe('/entities/o/relationships')
})

test('ConnectThroughEntity_Saved_AsksAgainForBothEntitiesAndThePicker', async () => {
  // Arrange
  const view = await openNames()
  const other = ['blueprints/getEntity', 'acme', { workspace: 'acme', id: 'c' }]
  await expect.poll(() => view.queryClient.getQueryState(other)?.status).toBe('success')
  const reads = (end: string) =>
    view.requests('GET').filter(([path]) => String(path).endsWith(end)).length
  const ends = ['/entities/o', '/entities/c', '/entity-bases']
  const before = ends.map(reads)

  // Act
  await add().click()

  // Assert
  for (const [index, end] of ends.entries()) {
    await expect.poll(() => reads(end)).toBeGreaterThan(before[index])
  }
})

test('ConnectThroughEntity_EntityNameAndSchemaName_CanBeChanged', async () => {
  // Arrange
  const view = await openChoice()
  await entityName().fill('Basket line')
  await expect.element(dialog().getByText('Schema name: basketLine')).toBeVisible()
  await dialog().getByRole('button', { name: 'Edit schema name' }).click()
  await dialog().getByRole('textbox', { name: 'Schema name' }).fill('line')

  // Act
  await next().click()
  await add().click()

  // Assert
  await expect.poll(() => view.requests('POST')).toHaveLength(1)
  expect(view.sent('POST')).toMatchObject({ name: 'Basket line', schemaName: 'line' })
})

test('ConnectThroughEntity_EntityNameMissing_StaysOnTheFirstStep', async () => {
  // Arrange
  await openChoice()
  await entityName().fill('')

  // Act
  await next().click()

  // Assert
  await expect.element(entityName()).toHaveAccessibleDescription(/Name is required\./)
  await expect.element(rule(many)).toBeChecked()
})

test('ConnectThroughEntity_SuggestedNameInUse_IsNumbered', async () => {
  // Arrange
  const items = [
    { id: 'c', name: 'Customer' },
    { id: 'x', name: 'Order customer' },
  ]

  // Act
  await openChoice({ server: { bases: () => Response.json({ items }) } })

  // Assert
  await expect.element(entityName()).toHaveValue('Order customer 2')
})

test('ConnectThroughEntity_TakenName_GoesBackAndSaysSoAtTheName', async () => {
  // Arrange
  const change = () => problem(409, 'ENTITY_SCHEMA_NAME_TAKEN')
  const view = await openNames({ server: { change } })
  await input(onOrder, 'Name').fill('Buyers')

  // Act
  await add().click()

  // Assert
  await expect
    .element(entityName())
    .toHaveAccessibleDescription(/An entity called Order customer already exists\./)
  expect(view.notifier.error).not.toHaveBeenCalled()
  await next().click()
  await expect.element(rule(many)).toBeChecked()
  await entityName().fill('Order line')
  await expect.element(entityName()).not.toHaveAccessibleDescription(/already exists/)
  await next().click()
  await expect.element(input(onOrder, 'Name')).toHaveValue('Buyers')
})

test('ConnectThroughEntity_TakenTypedSchemaName_NamesTheSchemaName', async () => {
  // Arrange
  await openChoice({ server: { change: () => problem(409, 'ENTITY_SCHEMA_NAME_TAKEN') } })
  await dialog().getByRole('button', { name: 'Edit schema name' }).click()
  await next().click()

  // Act
  await add().click()

  // Assert
  await expect
    .element(entityName())
    .toHaveAccessibleDescription(/The schema name orderCustomer is already used\./)
})

test.each([
  [
    0,
    'RELATIONSHIP_NAME_TAKEN',
    theOrder,
    'Order customer already has a relationship called Order.',
  ],
  [
    0,
    'RELATED_RELATIONSHIP_NAME_TAKEN',
    onOrder,
    'Order already has a relationship called Customers.',
  ],
  [
    1,
    'RELATIONSHIP_NAME_TAKEN',
    theCustomer,
    'Order customer already has a relationship called Customer.',
  ],
  [
    1,
    'RELATED_RELATIONSHIP_NAME_TAKEN',
    onCustomer,
    'Customer already has a relationship called Orders.',
  ],
])('ConnectThroughEntity_Reference%i%s_MarksThatName', async (index, code, group, message) => {
  // Arrange
  const view = await openNames({ server: { change: refused(index, code, message) } })

  // Act
  await add().click()

  // Assert
  await expect.element(input(group, 'Name')).toHaveAccessibleDescription(new RegExp(message))
  expect(page.getByRole('alert').query()).toBeNull()
  expect(view.notifier.error).not.toHaveBeenCalled()
  await input(group, 'Name').fill('Payer')
  await expect.element(input(group, 'Name')).not.toHaveAccessibleDescription(/already has/)
})

test('ConnectThroughEntity_RefusedNameChangedButNothingSent_DoesNotRefuseTheNewOne', async () => {
  // Arrange
  const change = refused(0, 'RELATED_RELATIONSHIP_NAME_TAKEN', 'Order already has it.')
  const view = await openNames({ server: { change } })
  await add().click()
  await expect.element(input(onOrder, 'Name')).toHaveAccessibleDescription(/already has/)
  await input(onOrder, 'Name').fill('Buyers')
  await input(onCustomer, 'Name').fill('')

  // Act
  await add().click()

  // Assert
  await expect.element(input(onCustomer, 'Name')).toHaveAccessibleDescription(/Name is required\./)
  await expect.element(input(onOrder, 'Name')).not.toHaveAccessibleDescription(/already has/)
  expect(view.requests('POST')).toHaveLength(1)
})

test('ConnectThroughEntity_RetiredSchemaName_AsksForAnotherOne', async () => {
  // Arrange
  const change = refused(1, 'RELATED_RELATIONSHIP_SCHEMA_NAME_RETIRED')
  await openNames({ server: { change } })

  // Act
  await add().click()

  // Assert
  await expect
    .element(input(onCustomer, 'Schema name'))
    .toHaveAccessibleDescription(/was used by a removed/)
})

test('ConnectThroughEntity_OtherRefusalOfAReference_IsShownInTheForm', async () => {
  // Arrange
  const change = refused(1, 'NOT_FOUND', 'The entity could not be found.')
  await openNames({ server: { change } })

  // Act
  await add().click()

  // Assert
  await expect
    .element(dialog().getByRole('alert'))
    .toHaveTextContent('The entity could not be found.')
})

test('ConnectThroughEntity_RefusedRequestFields_AreShownNextToThem', async () => {
  // Arrange
  const errors = {
    'References[1].ReverseName': ['Not this name.'],
    DisplayName: ['Not this entity.'],
  }
  await openNames({ server: { change: () => Response.json({ errors }, { status: 400 }) } })

  // Act
  await add().click()

  // Assert
  await expect.element(input(onCustomer, 'Name')).toHaveAccessibleDescription(/Not this name\./)
  await expect.element(dialog().getByRole('alert')).toHaveTextContent('Not this entity.')
})

test('ConnectThroughEntity_TakenSideName_IsRefusedBeforeSending', async () => {
  // Arrange
  const view = await openNames({ relationships: [relationship({ entityId: 'd', name: 'Payer' })] })

  // Act
  await input(onOrder, 'Name').fill('payer')
  await add().click()

  // Assert
  await expect
    .element(input(onOrder, 'Name'))
    .toHaveAccessibleDescription(/Order already has a relationship called payer\./)
  expect(view.requests('POST')).toHaveLength(0)
})

test.each([
  [500, 'UNEXPECTED_ERROR'],
  [409, 'MODEL_BUSY'],
])('ConnectThroughEntity_Failed%i_SaysSoAndKeepsWhatWasTyped', async (status, code) => {
  // Arrange
  const view = await openNames({ server: { change: () => problem(status, code) } })
  await input(onOrder, 'Name').fill('Buyers')

  // Act
  await add().click()

  // Assert
  await expect
    .poll(() => view.notifier.error.mock.calls[0]?.[0])
    .toBe('Could not add the relationship')
  await expect.element(input(onOrder, 'Name')).toHaveValue('Buyers')
  expect(view.notifier.success).not.toHaveBeenCalled()
})

test('ConnectThroughEntity_ToItself_LeavesTheSidesToBeNamed', async () => {
  // Arrange
  const sentence = 'Each person can have many other people, and the other way round'
  const view = await openChoice({ id: 'p' }, 'Person', sentence)
  await expect.element(entityName()).toHaveValue('Person link')
  await next().click()
  const titles = [
    'On Person, the people it has are called',
    'On Person link, the first person is called',
    'On Person link, the other person is called',
    'On Person, the people that have it are called',
  ]
  for (const title of titles) {
    await expect.element(input(title, 'Name')).toHaveValue('')
  }

  // Act
  const names = ['Similar', 'Person', 'Similar one', 'Similar to']
  for (const [index, title] of titles.entries()) {
    await input(title, 'Name').fill(names[index])
  }
  await add().click()

  // Assert
  await expect.poll(() => view.requests('POST')).toHaveLength(1)
  expect(view.sent('POST')).toMatchObject({
    name: 'Person link',
    relationships: [
      { entityId: 'p', name: 'Person', reverseName: 'Similar' },
      { entityId: 'p', name: 'Similar one', reverseName: 'Similar to' },
    ],
  })
})

test('ConnectThroughEntity_Back_KeepsWhatWasTyped', async () => {
  // Arrange
  await openNames()
  await input(theCustomer, 'Name').fill('Buyer')

  // Act
  await button('Back').click()

  // Assert
  await expect.element(entityName()).toHaveValue('Order customer')
  await next().click()
  await expect.element(input(theCustomer, 'Name')).toHaveValue('Buyer')
})

test('ConnectThroughEntity_AnotherEntityPicked_SuggestsAfresh', async () => {
  // Arrange
  await openChoice()
  await entityName().fill('Mine')

  // Act
  await pick('Delivery')
  await rule('Each order can have many deliveries, and the other way round').click()

  // Assert
  await expect.element(entityName()).toHaveValue('Order delivery')
})

test('ConnectThroughEntity_Slow_LocksTheFormAndCanBeGivenUp', async () => {
  // Arrange
  const view = await openNames({ server: { change: () => new Promise<Response>(() => {}) } })
  vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout', 'Date'] })
  await add().click()
  await expect.element(input(onOrder, 'Name')).toBeDisabled()

  // Act
  await vi.advanceTimersByTimeAsync(4000)
  vi.useRealTimers()

  // Assert
  await expect.element(page.getByText('may still be added', { exact: false })).toBeVisible()
  await button('Cancel').click()
  await expect.element(input(onOrder, 'Name')).toBeEnabled()
  expect(view.notifier.error).toHaveBeenCalled()
})

test.each(['light', 'dark'])('ConnectThroughEntity_Phone%s_FitsTheScreen', async (theme) => {
  // Arrange
  await page.viewport(390, 700)
  document.documentElement.classList.toggle('dark', theme === 'dark')

  // Act
  await openNames()

  // Assert
  await expect.element(add()).toBeInViewport()
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(390)
  await userEvent.keyboard('{Escape}')
  expect(side(onOrder).query()).toBeNull()
})

// Fails as a real request does when it is given up.
const untilAborted: typeof fetch = (_path, init) =>
  new Promise((_done, fail) => init?.signal?.addEventListener('abort', () => fail(new Error())))

// Saves, and answers the next reading of the order with what `read` gives.
async function saveThenRead(read: (entity: object) => Response | Promise<Response>) {
  const view = await openNames()
  const relationships = [relationship()]
  const saved = { ...view.server.entities.o, eTag: '8', relationships }
  view.fetch.mockImplementation(async (path, init) => {
    const isSave = init?.method === 'POST'
    if (isSave) {
      return Response.json({ id: 'n' })
    }

    return String(path).endsWith('/entities/o') ? read(saved) : problem(404, 'NOT_FOUND')
  })
  await add().click()

  return { view, saved }
}

test('ConnectThroughEntity_Saved_StaysLockedUntilTheEntityIsReadAgain', async () => {
  // Arrange
  const answer = heldBack<Response>()
  const { saved } = await saveThenRead(() => answer.promise)
  await expect.element(input(onOrder, 'Name')).toBeDisabled()

  // Act
  answer.resolve(Response.json(saved))

  // Assert
  await expect.element(dialog()).not.toBeInTheDocument()
  await expect.element(page.getByRole('listitem')).toBeVisible()
  await expect.element(button('Add relationship')).toHaveFocus()
})

test('ConnectThroughEntity_EntityNotReadAgain_ClosesAndReportsOnlySuccess', async () => {
  // Act
  const { view } = await saveThenRead(() => problem(500, 'UNEXPECTED_ERROR'))

  // Assert
  await expect.element(dialog()).not.toBeInTheDocument()
  expect(view.notifier.success).toHaveBeenCalled()
  expect(view.notifier.error).not.toHaveBeenCalled()
})

test('ConnectThroughEntity_EntitySlowToBeReadAgain_ClosesAllTheSame', async () => {
  // Arrange
  vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout', 'Date'] })
  await saveThenRead(() => new Promise<Response>(() => {}))

  // Act
  await vi.advanceTimersByTimeAsync(4000)
  vi.useRealTimers()

  // Assert
  await expect.element(dialog()).not.toBeInTheDocument()
})

test('ConnectThroughEntity_GivenUpAfterNext_KeepsTheSuggestedEntityName', async () => {
  // Arrange
  const items = [{ id: 'c', name: 'Customer' }]
  const bases = () => Response.json({ items })
  const view = await openNames({ server: { bases } })
  view.fetch.mockImplementationOnce(untilAborted)
  vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout', 'Date'] })
  await add().click()
  await vi.advanceTimersByTimeAsync(4000)
  vi.useRealTimers()
  // It was created after all.
  items.push({ id: 'n', name: 'Order customer' })
  const reads = view.requests('GET').length
  await button('Cancel').click()
  await expect.poll(() => view.requests('GET').length).toBeGreaterThan(reads)
  await button('Back').click()

  // Act
  await next().click()
  await add().click()

  // Assert
  await expect.poll(() => view.requests('POST')).toHaveLength(2)
  expect(view.sent('POST').name).toBe('Order customer')
})

test('ConnectThroughEntity_WithABase_NumbersTheSecondListAfterTheFirst', async () => {
  // Arrange
  const entities = {
    o: { ...sampleEntity('o', 'Order'), bases: [baseOf('c', 'Customer')] },
    c: sampleEntity('c', 'Customer'),
  }

  // Act
  await openNames({ server: { entities } })

  // Assert
  await expect.element(dialog().getByText('Schema name: orderCustomer2Ids')).toBeVisible()
})

test('ConnectThroughEntity_TypedNameWithoutItsSuffix_NumbersTheNextSideAfterItsFinalName', async () => {
  // Arrange
  await openNames()
  const first = dialog().getByRole('group', { name: theOrder })
  await first.getByRole('button', { name: 'Edit schema name' }).click()

  // Act
  await first.getByRole('textbox', { name: 'Schema name' }).fill('customer')

  // Assert
  await expect.element(dialog().getByText('Schema name: customer2Id')).toBeVisible()
})
