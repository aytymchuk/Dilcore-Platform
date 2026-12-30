import { beforeEach, expect, test } from 'vitest'
import { page } from 'vitest/browser'

import '@/shared/styles/global.css'

import { baseOf } from './fieldSamples'
import {
  button,
  dialog,
  input,
  openRelationships,
  pick,
  relationship,
  rule,
  sampleEntity,
  type Server,
} from './relationshipSamples'

const onOrder = 'On Order it is called'
const onCustomer = 'On Customer it is called'
const taken = /"Contact" already has a relationship with this name\./
const belongs = 'Each order belongs to one customer'
const many = 'Each order can have many customers, and the other way round'
const add = () => dialog().getByRole('button', { name: 'Add relationship' })

const saves: Server['change'] = (_method, _body, server) => Response.json(server.entities.o)

beforeEach(async () => {
  await page.viewport(1024, 800)
})

// An entity with a base that has relationships with these names.
function basedOnContact(id: string, name: string, ...names: string[]) {
  const theirs = names.map((called) =>
    relationship({ schemaName: called, entityId: 'd', entityName: 'Delivery', name: called }),
  )

  return { ...sampleEntity(id, name), bases: [baseOf('k', 'Contact', [], theirs)] }
}

async function openNames(
  entities: Server['entities'],
  { id = 'o', other = 'Customer', sentence = belongs } = {},
) {
  const view = await openRelationships({ id, server: { entities, change: saves } })
  await button('Add relationship').click()
  await pick(other)
  await rule(sentence).click()
  await button('Next').click()

  return view
}

async function expectRefused(group: string, name: string) {
  await input(group, 'Name').fill(name)
  await expect.element(input(group, 'Name')).toHaveAccessibleDescription(taken)
}

test('AddRelationship_NameOfABaseRelationship_IsSkippedAndRefused', async () => {
  // Arrange
  const entities = {
    o: basedOnContact('o', 'Order', 'Customer'),
    c: sampleEntity('c', 'Customer'),
  }
  const view = await openNames(entities)
  await expect.element(input(onOrder, 'Name')).toHaveValue('Customer 2')

  // Act
  await expectRefused(onOrder, ' customer ')

  // Assert
  await add().click()
  expect(view.requests('POST')).toHaveLength(0)
})

test('AddRelationship_NameOfABaseRelationshipThere_IsSkippedAndRefused', async () => {
  // Arrange
  const entities = {
    o: sampleEntity('o', 'Order'),
    c: basedOnContact('c', 'Customer', 'Orders'),
  }
  const view = await openNames(entities)
  await expect.element(input(onCustomer, 'Name')).toHaveValue('Orders 2')

  // Act
  await expectRefused(onCustomer, 'orders')

  // Assert
  await add().click()
  expect(view.requests('POST')).toHaveLength(0)
})

test('AddRelationship_ToItselfWithABaseName_RefusesItOnEitherSide', async () => {
  // Arrange
  const entities = { p: basedOnContact('p', 'Person', 'Manager') }
  const sentence = 'Each person belongs to one other person'
  await openNames(entities, { id: 'p', other: 'Person', sentence })

  // Act & Assert
  await expectRefused('What do you call the one person?', 'manager')
  await input('What do you call the one person?', 'Name').fill('Boss')
  await expectRefused('What do you call the many people?', 'MANAGER')
})

test('ConnectThroughEntity_NamesOfBaseRelationships_AreSkippedAndRefused', async () => {
  // Arrange
  const entities = {
    o: basedOnContact('o', 'Order', 'Customers'),
    c: basedOnContact('c', 'Customer', 'Orders'),
  }
  const view = await openNames(entities, { sentence: many })
  await expect.element(input(onOrder, 'Name')).toHaveValue('Customers 2')
  await expect.element(input(onCustomer, 'Name')).toHaveValue('Orders 2')

  // Act
  await expectRefused(onOrder, 'customers')
  await expectRefused(onCustomer, 'orders')

  // Assert
  await add().click()
  expect(view.requests('POST')).toHaveLength(0)
})

async function openEdit(entities: Server['entities']) {
  const view = await openRelationships({ server: { entities, change: saves } })
  await button('Edit Billing customer').click()

  return view
}

const mine = () => ({ relationships: [relationship()] })

test('EditRelationship_NameOfABaseRelationship_IsRefusedOnEitherSide', async () => {
  // Arrange
  const view = await openEdit({
    o: { ...basedOnContact('o', 'Order', 'Payer'), ...mine() },
    c: basedOnContact('c', 'Customer', 'Bills'),
  })

  // Act
  await expectRefused(onOrder, 'payer')
  await expectRefused(onCustomer, 'bills')

  // Assert
  await button('Save changes').click()
  expect(view.requests('PUT')).toHaveLength(0)
})

test('EditRelationship_UnchangedNameThatABaseHas_CanStillBeSaved', async () => {
  // Arrange
  const view = await openEdit({
    o: { ...basedOnContact('o', 'Order', 'Billing customer'), ...mine() },
    c: basedOnContact('c', 'Customer', 'Orders to pay'),
  })

  // Act
  await input(onOrder, 'Description').fill('Who pays')
  await button('Save changes').click()

  // Assert
  await expect.poll(() => view.requests('PUT')).toHaveLength(1)
})

test('AddRelationship_SchemaNameOfARenamedBaseRelationship_IsNumbered', async () => {
  // Arrange
  const renamed = (schemaName: string) =>
    relationship({ schemaName, entityId: 'd', entityName: 'Delivery', name: `Was ${schemaName}` })
  const entities = {
    o: { ...sampleEntity('o', 'Order'), bases: [baseOf('k', 'Contact', [], [renamed('payer')])] },
    c: { ...sampleEntity('c', 'Customer'), bases: [baseOf('k', 'Party', [], [renamed('bills')])] },
  }
  const view = await openNames(entities)

  // Act
  await input(onOrder, 'Name').fill('Payer')
  await input(onCustomer, 'Name').fill('Bills')
  await add().click()

  // Assert
  await expect.poll(() => view.requests('POST')).toHaveLength(1)
  expect(view.sent('POST')).toMatchObject({ schemaName: 'payer2', reverseSchemaName: 'bills2' })
})

test('EditRelationship_SwappedNamesAlongOneChain_AreNotTakenForTheBaseOnes', async () => {
  // Arrange
  const mySide = relationship()
  const otherSide = relationship({
    schemaName: mySide.reverseSchemaName ?? '',
    reverseSchemaName: mySide.schemaName,
    entityId: 'o',
    entityName: 'Order',
    name: mySide.reverseName,
    reverseName: mySide.name,
  })
  const view = await openEdit({
    o: {
      ...sampleEntity('o', 'Order'),
      relationships: [mySide],
      bases: [baseOf('c', 'Customer', [], [otherSide])],
    },
    c: { ...sampleEntity('c', 'Customer'), relationships: [otherSide] },
  })

  // Act
  await input(onOrder, 'Name').fill(mySide.reverseName ?? '')
  await input(onCustomer, 'Name').fill(mySide.name ?? '')
  await button('Save changes').click()

  // Assert
  await expect.poll(() => view.requests('PUT')).toHaveLength(1)
})

test('AddRelationship_NamesOfADerivedEntity_AreNumberedAround', async () => {
  // Arrange
  const theirs = { schemaName: 'customer', name: 'Customer' }
  const derived = [{ id: 'r', name: 'Rush order', relationships: [theirs] }]
  const entities = {
    o: { ...sampleEntity('o', 'Order'), derived },
    c: sampleEntity('c', 'Customer'),
  }
  const view = await openNames(entities)
  await expect.element(input(onOrder, 'Name')).toHaveValue('Customer 2')

  // Act
  await add().click()

  // Assert
  await expect.poll(() => view.requests('POST')).toHaveLength(1)
  expect(view.sent('POST')).toMatchObject({ name: 'Customer 2', schemaName: 'customer2' })
})
