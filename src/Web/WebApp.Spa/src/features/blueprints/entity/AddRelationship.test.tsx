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
import { baseOf, savedField } from './fieldSamples'

const onOrder = 'On Order it is called'
const onCustomer = 'On Customer it is called'
const belongs = 'Each order belongs to one customer'

beforeEach(async () => {
  await page.viewport(1024, 800)
  document.documentElement.classList.remove('dark')
})

// Saves what was sent as the only relationship of the order.
const saves: Server['change'] = (_method, body, server) => {
  const added = { ...body, entityName: 'Customer', leadsTo: null }
  const saved = added as unknown as ReturnType<typeof relationship>
  server.entities.o = { ...server.entities.o, eTag: '8', relationships: [saved] }

  return Response.json(server.entities.o)
}

async function openAdd(options: Parameters<typeof openRelationships>[0] = {}) {
  const view = await openRelationships(options)
  await button('Add relationship').click()

  return view
}

async function toNames(entity = 'Customer', sentence = belongs) {
  await pick(entity)
  await rule(sentence).click()
  await button('Next').click()
}

async function openNames(options: Parameters<typeof openRelationships>[0] = {}) {
  const view = await openAdd({ ...options, server: { change: saves, ...options.server } })
  await toNames()

  return view
}

const add = () => dialog().getByRole('button', { name: 'Add relationship' })

test('AddRelationship_Opened_AsksForTheOtherEntityFirst', async () => {
  // Act
  await openAdd()

  // Assert
  await expect.element(heading('Add relationship to Order')).toBeVisible()
  await expect.element(text('You can also pick Order itself.')).toBeVisible()
  expect(page.getByRole('radio').elements()).toHaveLength(0)
  await expect.element(button('Next')).toHaveAttribute('aria-disabled', 'true')
})

test('AddRelationship_Searched_ListsTheEntitiesThatMatch', async () => {
  // Arrange
  await openAdd()
  await page.getByRole('button', { name: /^Connect Order with/ }).click()

  // Act
  await page.getByRole('textbox', { name: 'Search entities' }).fill('cus')

  // Assert
  await expect.element(button('Customer')).toBeVisible()
  expect(button('Delivery').query()).toBeNull()
  await userEvent.keyboard('{Enter}')
  await expect.element(rule(belongs)).toBeVisible()
})

test('AddRelationship_SearchWithoutAMatch_SaysSo', async () => {
  // Arrange
  await openAdd()
  await page.getByRole('button', { name: /^Connect Order with/ }).click()

  // Act
  await page.getByRole('textbox', { name: 'Search entities' }).fill('zzz')
  await userEvent.keyboard('{Enter}')

  // Assert
  await expect.element(heading('Nothing matches “zzz”')).toBeVisible()
  expect(page.getByRole('radio').elements()).toHaveLength(0)
})

test('AddRelationship_SearchCleared_ShowsAllTheEntitiesAgain', async () => {
  // Arrange
  await openAdd()
  await page.getByRole('button', { name: /^Connect Order with/ }).click()
  const search = page.getByRole('textbox', { name: 'Search entities' })
  await search.fill('zzz')

  // Act
  await button('Clear search').click()

  // Assert
  await expect.element(search).toHaveValue('')
  await expect.element(search).toHaveFocus()
  await expect.element(button('Delivery')).toBeVisible()
})

test('AddRelationship_EntitiesNotLoaded_SaysWhy', async () => {
  // Arrange
  const bases = () => problem(403, 'FORBIDDEN')

  // Act
  await openAdd({ server: { bases } })

  // Assert
  await expect.element(heading('Access denied')).toBeVisible()
})

test('AddRelationship_EntityPicked_OffersTheFourRulesWithNoneChosen', async () => {
  // Arrange
  await openAdd()

  // Act
  await pick('Customer')

  // Assert
  const rules = [
    [belongs, 'Each customer can have many orders'],
    ['Each order can have many customers', 'Each customer belongs to one order'],
    ['Each order has one customer', 'Each customer has one order'],
    [
      'Each order can have many customers, and the other way round',
      'Each customer can be in many orders',
    ],
  ]
  expect(page.getByRole('radio').elements()).toHaveLength(4)
  for (const [sentence, other] of rules) {
    await expect.element(rule(sentence)).not.toBeChecked()
    await expect.element(rule(sentence)).toHaveAccessibleDescription(other)
  }
})

test.each([
  [belongs, 'ManyToOne', 'Customer', 'Orders', 'customerId', 'orderIds'],
  [
    'Each order can have many customers',
    'OneToMany',
    'Customers',
    'Order',
    'customerIds',
    'orderId',
  ],
  ['Each order has one customer', 'OneToOne', 'Customer', 'Order', 'customerId', 'orderId'],
])(
  'AddRelationship_%s_SendsTheRuleWithTheSuggestedNames',
  async (sentence, type, own, other, ownSchema, otherSchema) => {
    // Arrange
    const view = await openAdd({ server: { change: saves } })
    await toNames('Customer', sentence)
    await expect.element(input(onOrder, 'Name')).toHaveValue(own)
    await expect.element(input(onCustomer, 'Name')).toHaveValue(other)
    await expect.element(side(onOrder).getByText(`Schema name: ${ownSchema}`)).toBeVisible()
    await expect.element(side(onCustomer).getByText(`Schema name: ${otherSchema}`)).toBeVisible()

    // Act
    await add().click()

    // Assert
    await expect.element(dialog()).not.toBeInTheDocument()
    expect(view.path('POST')).toBe('/bff/workspaces/acme/entities/o/relationships')
    expect(view.sent('POST')).toEqual({
      type,
      entityId: 'c',
      schemaName: '',
      name: own,
      description: '',
      reverseSchemaName: '',
      reverseName: other,
      reverseDescription: '',
    })
  },
)

test('AddRelationship_Saved_ConfirmsAndShowsTheRow', async () => {
  // Arrange
  const view = await openNames()
  await input(onOrder, 'Name').fill('Delivery customer')
  await input(onOrder, 'Description').fill(' Who it goes to ')

  // Act
  await add().click()

  // Assert
  await expect.element(page.getByRole('listitem')).toMatchTextContent(/Delivery customer/)
  expect(view.notifier.success).toHaveBeenCalledWith('Relationship added', 'Delivery customer')
  expect(view.onChanged).toHaveBeenCalled()
  expect(view.sent('POST')).toMatchObject({
    schemaName: '',
    description: 'Who it goes to',
  })
})

test('AddRelationship_Saved_AsksAgainForTheOtherEntity', async () => {
  // Arrange
  const view = await openNames()
  const other = ['blueprints/getEntity', 'acme', { workspace: 'acme', id: 'c' }]
  await expect.poll(() => view.queryClient.getQueryState(other)?.status).toBe('success')

  // Act
  await add().click()

  // Assert
  await expect.poll(() => view.queryClient.getQueryState(other)?.isInvalidated).toBe(true)
})

test('AddRelationship_Names_AreMarkedSuggestedUntilChangedOrLeft', async () => {
  // Arrange
  await openNames()
  await expect.element(input(onOrder, 'Name')).toHaveAccessibleDescription(/Suggested/)
  await expect.element(input(onCustomer, 'Name')).toHaveAccessibleDescription(/Suggested/)

  // Act
  await input(onOrder, 'Name').click()
  await userEvent.tab()
  await input(onCustomer, 'Name').fill('Orders to receive')

  // Assert
  await expect.element(input(onOrder, 'Name')).not.toHaveAccessibleDescription(/Suggested/)
  await expect.element(input(onCustomer, 'Name')).not.toHaveAccessibleDescription(/Suggested/)
  await expect.element(input(onOrder, 'Name')).toHaveValue('Customer')
})

test('AddRelationship_Back_KeepsWhatWasChosenAndTyped', async () => {
  // Arrange
  await openNames()
  await input(onOrder, 'Name').fill('Payer')

  // Act
  await button('Back').click()

  // Assert
  await expect.element(rule(belongs)).toBeChecked()
  await button('Next').click()
  await expect.element(input(onOrder, 'Name')).toHaveValue('Payer')
})

test('AddRelationship_BackWithNothingBeingSent_ShowsNoMessage', async () => {
  // Arrange
  const view = await openNames()

  // Act
  await button('Back').click()

  // Assert
  await expect.element(rule(belongs)).toBeChecked()
  expect(view.notifier.error).not.toHaveBeenCalled()
})

test('AddRelationship_RefusedNameChangedButNothingSent_DoesNotRefuseTheNewOne', async () => {
  // Arrange
  const change = () => problem(409, 'RELATIONSHIP_NAME_TAKEN', 'Order already has it.')
  const view = await openNames({ server: { change } })
  await add().click()
  await expect.element(input(onOrder, 'Name')).toHaveAccessibleDescription(/already has/)
  await input(onOrder, 'Name').fill('Invoices')
  await input(onCustomer, 'Name').fill('')

  // Act
  await add().click()

  // Assert
  await expect.element(input(onCustomer, 'Name')).toHaveAccessibleDescription(/Name is required\./)
  await expect.element(input(onOrder, 'Name')).not.toHaveAccessibleDescription(/already has/)
  expect(view.requests('POST')).toHaveLength(1)
})

test('AddRelationship_PickerOpenedAgain_MarksTheChosenEntity', async () => {
  // Arrange
  await openAdd()
  await pick('Customer')

  // Act
  await page.getByRole('button', { name: /^Connect .+ with/ }).click()

  // Assert
  await expect.element(button('Customer')).toHaveAttribute('aria-current', 'true')
  await expect.element(button('Delivery')).not.toHaveAttribute('aria-current')
})

test('AddRelationship_AnotherEntityPicked_StartsTheNamesAfresh', async () => {
  // Arrange
  await openNames()
  await input(onOrder, 'Name').fill('Payer')
  await button('Back').click()

  // Act
  await pick('Delivery')
  await expect.element(button('Next')).toHaveAttribute('aria-disabled', 'true')
  await rule('Each order belongs to one delivery').click()
  await button('Next').click()

  // Assert
  await expect.element(input(onOrder, 'Name')).toHaveValue('Delivery')
})

test('AddRelationship_AlreadyConnected_NamesThemAndAsksForANewName', async () => {
  // Arrange
  const view = await openAdd({ relationships: [relationship()], server: { change: saves } })
  await pick('Customer')
  const notice =
    'Order and Customer are already connected through Billing customer. Give the new one a name that tells them apart.'
  await expect.element(dialog().getByRole('note')).toHaveTextContent(notice)
  await rule(belongs).click()
  await button('Next').click()
  await expect.element(input(onOrder, 'Name')).toHaveValue('')

  // Act
  await add().click()

  // Assert
  await expect.element(input(onOrder, 'Name')).toHaveAccessibleDescription(/Name is required\./)
  expect(view.requests('POST')).toHaveLength(0)
  await input(onOrder, 'Name').fill('Delivery customer')
  await add().click()
  await expect.poll(() => view.requests('POST')).toHaveLength(1)
})

test('AddRelationship_ConnectedTwice_JoinsTheNamesWithAnd', async () => {
  // Arrange
  const second = relationship({ schemaName: 'payer', name: 'Payer' })
  await openAdd({ relationships: [relationship(), second] })

  // Act
  await pick('Customer')

  // Assert
  await expect
    .element(dialog().getByRole('note'))
    .toMatchTextContent(/already connected through Billing customer and Payer\./)
})

test('AddRelationship_TakenName_IsRefusedNextToIt', async () => {
  // Arrange
  const view = await openNames({ relationships: [relationship()] })

  // Act
  await input(onOrder, 'Name').fill(' billing CUSTOMER ')

  // Assert
  await expect
    .element(input(onOrder, 'Name'))
    .toHaveAccessibleDescription(/Order already has a relationship called billing CUSTOMER\./)
  await add().click()
  expect(view.requests('POST')).toHaveLength(0)
})

test('AddRelationship_NameTakenOnTheOtherEntity_IsSkippedAndRefused', async () => {
  // Arrange
  const theirs = relationship({ entityId: 'd', entityName: 'Delivery', name: 'Orders' })
  const entities = {
    o: sampleEntity('o', 'Order'),
    c: sampleEntity('c', 'Customer', [theirs]),
  }

  // Act
  await openNames({ server: { entities } })

  // Assert
  await expect.element(input(onCustomer, 'Name')).toHaveValue('Orders 2')
  await input(onCustomer, 'Name').fill('orders')
  await expect
    .element(input(onCustomer, 'Name'))
    .toHaveAccessibleDescription(/Customer already has a relationship called orders\./)
})

test.each([
  [
    'RELATIONSHIP_NAME_TAKEN',
    onOrder,
    '"Rush order", which is based on this entity, already has a relationship with this name.',
  ],
  [
    'RELATED_RELATIONSHIP_NAME_TAKEN',
    onCustomer,
    "A relationship named 'Orders' already exists on entity 'Customer'.",
  ],
])('AddRelationship_%s_ShowsTheReasonNextToThatName', async (code, group, message) => {
  // Arrange
  const view = await openNames({ server: { change: () => problem(409, code, message) } })

  // Act
  await add().click()

  // Assert
  await expect.element(input(group, 'Name')).toHaveAccessibleDescription(new RegExp(message))
  expect(view.notifier.error).not.toHaveBeenCalled()
  await input(group, 'Name').fill('Payer')
  await expect.element(input(group, 'Name')).not.toHaveAccessibleDescription(/already/)
})

test.each([
  ['RELATIONSHIP_SCHEMA_NAME_RETIRED', onOrder, 'customerId'],
  ['RELATED_RELATIONSHIP_SCHEMA_NAME_RETIRED', onCustomer, 'orderIds'],
])('AddRelationship_%s_AsksForAnotherSchemaName', async (code, group, generated) => {
  // Arrange
  const view = await openNames({ server: { change: () => problem(400, code) } })

  // Act
  await add().click()

  // Assert
  const schemaName = input(group, 'Schema name')
  await expect.element(schemaName).toHaveValue(generated)
  await expect.element(schemaName).toHaveAccessibleDescription(/was used by a removed/)
  expect(view.notifier.error).not.toHaveBeenCalled()
  await schemaName.fill(`${generated}New`)
  await add().click()
  await expect.poll(() => view.requests('POST')).toHaveLength(2)
  expect(Object.values(view.sent('POST'))).toContain(`${generated}New`)
})

test('AddRelationship_SchemaName_CanBeChangedBeforeSaving', async () => {
  // Arrange
  const view = await openNames()
  await expect.element(side(onOrder).getByText('Schema name: customerId')).toBeVisible()
  await side(onOrder).getByRole('button', { name: 'Edit schema name' }).click()

  // Act
  await input(onOrder, 'Schema name').fill('Wrong one')
  await add().click()

  // Assert
  await expect
    .element(input(onOrder, 'Schema name'))
    .toHaveAccessibleDescription(/Start with a small letter/)
  await input(onOrder, 'Schema name').fill('payer')
  await add().click()
  await expect.poll(() => view.requests('POST')).toHaveLength(1)
  expect(view.sent('POST').schemaName).toBe('payer')
})

test('AddRelationship_NameInAnotherAlphabet_KeepsTheSchemaName', async () => {
  // Arrange
  await openNames()

  // Act
  await input(onOrder, 'Name').fill('Käufer')

  // Assert
  await expect.element(side(onOrder).getByText('Schema name: customerId')).toBeVisible()
  expect(input(onOrder, 'Schema name').query()).toBeNull()
})

test('AddRelationship_FieldWithTheSchemaName_NumbersTheSide', async () => {
  // Arrange
  const entities = {
    o: { ...sampleEntity('o', 'Order'), fields: [savedField('Customer id')] },
    c: sampleEntity('c', 'Customer'),
  }

  // Act
  await openNames({ server: { entities } })

  // Assert
  await expect.element(side(onOrder).getByText('Schema name: customer2Id')).toBeVisible()
})

test('AddRelationship_ToItself_NumbersTheSecondSide', async () => {
  // Arrange
  await openAdd({ id: 'p', server: { change: saves } })
  const one = 'Each person has one other person'

  // Act
  await toNames('Person', one)

  // Assert
  await expect.element(dialog().getByText('Schema name: personId')).toBeVisible()
  await expect.element(dialog().getByText('Schema name: person2Id')).toBeVisible()
})

test('AddRelationship_ToItself_OffersThreeRulesAndAsksWhoIsWho', async () => {
  // Arrange
  const view = await openAdd({ id: 'p', server: { change: saves } })
  await pick('Person')
  await expect.element(rule('Each person belongs to one other person')).toBeVisible()
  await expect.element(rule('Each person has one other person')).toBeVisible()
  expect(page.getByRole('radio').elements()).toHaveLength(3)
  await rule('Each person belongs to one other person').click()

  // Act
  await button('Next').click()

  // Assert
  await expect.element(heading('Connect Person with itself')).toBeVisible()
  const one = 'What do you call the one person?'
  const many = 'What do you call the many people?'
  await expect.element(input(one, 'Name')).toHaveValue('')
  await expect.element(input(many, 'Name')).not.toHaveAccessibleDescription(/already has/)
  await input(one, 'Name').fill('Manager')
  await input(many, 'Name').fill('manager')
  await expect
    .element(input(many, 'Name'))
    .toHaveAccessibleDescription(/Person already has a relationship called manager\./)
  await input(many, 'Name').fill('Team members')
  await add().click()
  await expect.poll(() => view.requests('POST')).toHaveLength(1)
  expect(view.sent('POST')).toMatchObject({
    type: 'ManyToOne',
    entityId: 'p',
    name: 'Manager',
    reverseName: 'Team members',
  })
})

test.each([
  [500, 'UNEXPECTED_ERROR'],
  [409, 'MODEL_BUSY'],
])('AddRelationship_Failed%i_SaysSoAndKeepsWhatWasTyped', async (status, code) => {
  // Arrange
  const view = await openNames({ server: { change: () => problem(status, code) } })
  await input(onOrder, 'Name').fill('Payer')

  // Act
  await add().click()

  // Assert
  await expect
    .poll(() => view.notifier.error.mock.calls[0]?.[0])
    .toBe('Could not add the relationship')
  await expect.element(input(onOrder, 'Name')).toHaveValue('Payer')
  expect(page.getByText('Not saved.').query()).toBeNull()
})

test('AddRelationship_RefusedFields_ShowsThemNextToTheirInputs', async () => {
  // Arrange
  const errors = { ReverseName: ['ReverseName is not allowed.'], Type: ['Type is not allowed.'] }
  await openNames({ server: { change: () => Response.json({ errors }, { status: 400 }) } })

  // Act
  await add().click()

  // Assert
  await expect
    .element(input(onCustomer, 'Name'))
    .toHaveAccessibleDescription(/ReverseName is not allowed\./)
  await expect.element(text('Type is not allowed.')).toBeVisible()
})

test('AddRelationship_Slow_LocksTheFormAndCanBeGivenUp', async () => {
  // Arrange
  const view = await openNames({ server: { change: () => new Promise<Response>(() => {}) } })
  vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout', 'Date'] })
  await add().click()
  await expect.element(button('Back')).toBeDisabled()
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

test('AddRelationship_Closed_ForgetsWhatWasTypedAndGivesBackTheFocus', async () => {
  // Arrange
  await openNames()

  // Act
  await userEvent.keyboard('{Escape}')

  // Assert
  await expect.element(dialog()).not.toBeInTheDocument()
  await expect.element(button('Add relationship')).toHaveFocus()
  await button('Add relationship').click()
  await expect.element(button('Next')).toHaveAttribute('aria-disabled', 'true')
})

test('AddRelationship_WithFieldsNotSavedYet_KeepsThem', async () => {
  // Arrange
  await openRelationships({ at: 'fields', server: { change: saves } })
  await button('Add field').click()
  await dialog().getByRole('textbox', { name: 'Name', exact: true }).fill('Total')
  await dialog()
    .getByRole('radio', { name: /^Number/ })
    .click()
  await button('Add to the list').click()
  await page.getByRole('link', { name: 'Relationships' }).click()
  await button('Add relationship').click()
  await toNames()

  // Act
  await add().click()
  await expect.element(page.getByRole('listitem')).toBeVisible()
  await page.getByRole('link', { name: 'Fields' }).click()

  // Assert
  await expect.element(button('Edit Total')).toBeVisible()
  await expect.element(button('Save changes')).toBeVisible()
})

test.each(['light', 'dark'])('AddRelationship_Phone%s_FitsTheScreen', async (theme) => {
  // Arrange
  await page.viewport(390, 700)
  document.documentElement.classList.toggle('dark', theme === 'dark')

  // Act
  await openNames()

  // Assert
  await expect.element(add()).toBeInViewport()
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(390)
})

async function refuseThenChangeTheRule() {
  await add().click()
  await expect
    .element(input(onCustomer, 'Name'))
    .toHaveAccessibleDescription(/Customer already has it/)
  await button('Back').click()
  await rule('Each order can have many customers').click()
  await button('Next').click()
}

test('AddRelationship_RuleChangedAfterRetiredSchemaName_DoesNotRefuseTheNewOne', async () => {
  // Arrange
  const change = () => problem(400, 'RELATED_RELATIONSHIP_SCHEMA_NAME_RETIRED')
  await openNames({ server: { change } })
  await add().click()
  await expect.element(input(onCustomer, 'Schema name')).toHaveAccessibleDescription(/removed/)
  await button('Back').click()

  // Act
  await rule('Each order can have many customers').click()
  await button('Next').click()

  // Assert
  await expect.element(side(onCustomer).getByText('Schema name: orderId')).toBeVisible()
  expect(input(onCustomer, 'Schema name').query()).toBeNull()
})

test('AddRelationship_RuleChangedAfterRefusedTypedName_StillRefusesIt', async () => {
  // Arrange
  const change = () => problem(409, 'RELATED_RELATIONSHIP_NAME_TAKEN', 'Customer already has it.')
  await openNames({ server: { change } })
  await input(onCustomer, 'Name').fill('Bills')

  // Act
  await refuseThenChangeTheRule()

  // Assert
  await expect.element(input(onCustomer, 'Name')).toHaveValue('Bills')
  await expect
    .element(input(onCustomer, 'Name'))
    .toHaveAccessibleDescription(/Customer already has it/)
})

const orderKey = ['blueprints/getEntity', 'acme', { workspace: 'acme', id: 'o' }]

test('AddRelationship_Saved_IsNotOverwrittenByAnAnswerStillOnItsWay', async () => {
  // Arrange
  const view = await openNames()
  const before = view.server.entities.o
  const older = heldBack<Response>()
  const reads = view.requests('GET').length
  view.fetch.mockImplementationOnce(() => older.promise)
  void view.queryClient.refetchQueries({ queryKey: orderKey, exact: true })
  await expect.poll(() => view.requests('GET').length).toBeGreaterThan(reads)
  await add().click()
  await expect.element(dialog()).not.toBeInTheDocument()

  // Act
  older.resolve(Response.json(before))

  // Assert
  await expect.poll(() => view.queryClient.getQueryState(orderKey)?.fetchStatus).toBe('idle')
  expect(view.queryClient.getQueryData(orderKey)).toMatchObject({ eTag: '8' })
  await expect.element(page.getByRole('listitem')).toBeVisible()
})

test('AddRelationship_SavedWithoutTheBasisName_KeepsTheNameItHad', async () => {
  // Arrange
  const basedOn = { id: 'b', name: 'Document' }
  const entities = {
    o: { ...sampleEntity('o', 'Order'), basedOn },
    c: sampleEntity('c', 'Customer'),
  }
  const change: Server['change'] = () =>
    Response.json({ ...entities.o, eTag: '8', basedOn: { id: 'b', name: '' } })
  const view = await openNames({ server: { entities, change } })

  // Act
  await add().click()

  // Assert
  await expect.element(dialog()).not.toBeInTheDocument()
  expect(view.queryClient.getQueryData(orderKey)).toMatchObject({ eTag: '8', basedOn })
})

test('AddRelationship_SavedWithoutTheDerivedEntities_KeepsTheOnesItHad', async () => {
  // Arrange
  const derived = [{ id: 'd', name: 'Rush order' }]
  const entities = {
    o: { ...sampleEntity('o', 'Order'), derived },
    c: sampleEntity('c', 'Customer'),
  }
  const change: Server['change'] = () =>
    Response.json({ ...entities.o, eTag: '8', derived: [], derivedIncomplete: true })
  const view = await openNames({ server: { entities, change } })

  // Act
  await add().click()

  // Assert
  await expect.element(dialog()).not.toBeInTheDocument()
  expect(view.queryClient.getQueryData(orderKey)).toMatchObject({ eTag: '8', derived })
})

test('AddRelationship_DerivedEntitiesGoneSinceTheRead_AreCleared', async () => {
  // Arrange
  const entities = {
    o: { ...sampleEntity('o', 'Order'), derived: [{ id: 'd', name: 'Rush order' }] },
    c: sampleEntity('c', 'Customer'),
  }
  const change: Server['change'] = () =>
    Response.json({ ...entities.o, eTag: '8', derived: [], derivedIncomplete: false })
  const view = await openNames({ server: { entities, change } })

  // Act
  await add().click()

  // Assert
  await expect
    .poll(() => view.queryClient.getQueryData(orderKey))
    .toMatchObject({ eTag: '8', derived: [] })
})

test('AddRelationship_RemovedFieldWithTheSchemaName_NumbersTheSide', async () => {
  // Arrange
  const retiredFieldPaths = ['customerId', 'lines.customer2Id']
  const entities = {
    o: { ...sampleEntity('o', 'Order'), retiredFieldPaths },
    c: sampleEntity('c', 'Customer'),
  }

  // Act
  await openNames({ server: { entities } })

  // Assert
  await expect.element(side(onOrder).getByText('Schema name: customer2Id')).toBeVisible()
})

test('AddRelationship_ToItselfWithATypedName_NumbersTheOtherSideAfterItsFinalName', async () => {
  // Arrange
  await openAdd({ id: 'p', server: { change: saves } })
  await toNames('Person', 'Each person has one other person')
  await dialog().getByRole('button', { name: 'Edit schema name' }).first().click()

  // Act
  await dialog().getByRole('textbox', { name: 'Schema name' }).fill('person')

  // Assert
  await expect.element(dialog().getByText('Schema name: person2Id')).toBeVisible()
})

test('AddRelationship_WithABase_NumbersTheOtherSideAfterItsFinalName', async () => {
  // Arrange
  const entities = {
    o: { ...sampleEntity('o', 'Order'), bases: [baseOf('c', 'Customer')] },
    c: sampleEntity('c', 'Customer'),
  }
  await openAdd({ server: { entities, change: saves } })
  await toNames('Customer', 'Each order has one customer')
  await side(onOrder).getByRole('button', { name: 'Edit schema name' }).click()

  // Act
  await input(onOrder, 'Schema name').fill('order')

  // Assert
  await expect.element(side(onCustomer).getByText('Schema name: order2Id')).toBeVisible()
})

test('AddRelationship_SchemaNameOpenedAndLeft_IsLeftForTheApiToMake', async () => {
  // Arrange
  const view = await openNames()
  await side(onOrder).getByRole('button', { name: 'Edit schema name' }).click()
  await expect.element(input(onOrder, 'Schema name')).toHaveValue('customerId')

  // Act
  await add().click()

  // Assert
  await expect.poll(() => view.requests('POST')).toHaveLength(1)
  expect(view.sent('POST').schemaName).toBe('')
})

test('AddRelationship_SchemaNameOpenedAndLeft_FollowsTheRule', async () => {
  // Arrange
  await openNames()
  await side(onOrder).getByRole('button', { name: 'Edit schema name' }).click()
  await button('Back').click()

  // Act
  await rule('Each order can have many customers').click()
  await button('Next').click()

  // Assert
  await expect.element(input(onOrder, 'Schema name')).toHaveValue('customerIds')
})
