import { beforeEach, expect, test, vi } from 'vitest'
import { page } from 'vitest/browser'

import { mayBeDone } from '@/shared/mediator/errorToastBehavior'
import '@/shared/styles/global.css'

import {
  button,
  dialog,
  heading,
  input,
  openRelationships,
  problem,
  relationship,
  sampleEntity,
  type Server,
  text,
} from './relationshipSamples'

const onOrder = 'On Order it is called'
const onCustomer = 'On Customer it is called'
const save = () => button('Save changes')

beforeEach(async () => {
  await page.viewport(1024, 800)
})

const saves: Server['change'] = (_method, body, server) => {
  const [first] = server.entities.o.relationships
  const changed = { ...first, ...body }
  server.entities.o = { ...server.entities.o, eTag: '8', relationships: [changed] }

  return Response.json(server.entities.o)
}

async function openEdit(options: Parameters<typeof openRelationships>[0] = {}) {
  const view = await openRelationships({
    relationships: [relationship()],
    ...options,
    server: { change: saves, ...options.server },
  })
  await button('Edit Billing customer').click()

  return view
}

test('EditRelationship_Opened_ShowsTheRuleWithoutChangingIt', async () => {
  // Act
  await openEdit()

  // Assert
  await expect.element(heading('Edit relationship')).toBeVisible()
  await expect
    .element(text('Each order belongs to one customer. Each customer can have many orders.'))
    .toBeVisible()
  await expect
    .element(dialog().getByText('This stays the same once it is saved.', { exact: false }))
    .toBeVisible()
  await expect.element(dialog().getByText('Schema name: ordersToPay')).toBeVisible()
  expect(page.getByRole('radio').elements()).toHaveLength(0)
  expect(page.getByRole('button', { name: /Edit schema name/ }).query()).toBeNull()
  await expect.element(save()).toHaveAttribute('aria-disabled', 'true')
})

test('EditRelationship_BothSidesChanged_SavesThemAndConfirms', async () => {
  // Arrange
  const view = await openEdit()
  await input(onOrder, 'Name').fill('Payer')
  await input(onCustomer, 'Name').fill('Bills')
  await input(onCustomer, 'Description').fill('')

  // Act
  await save().click()

  // Assert
  await expect.element(dialog()).not.toBeInTheDocument()
  expect(view.path('PUT')).toBe('/bff/workspaces/acme/entities/o/relationships/billingCustomer')
  expect(view.sent('PUT')).toEqual({
    eTag: '7',
    name: 'Payer',
    description: 'Who receives the invoice',
    reverseName: 'Bills',
    reverseDescription: '',
  })
  await expect.element(page.getByRole('listitem')).toMatchTextContent(/Payer/)
  expect(view.notifier.success).toHaveBeenCalledWith('Relationship saved', 'Payer')
})

test('EditRelationship_FromTheOtherRowOfItsOwn_RenamesFromThatSide', async () => {
  // Arrange
  const self = { entityId: 'p', entityName: 'Person', description: null }
  const manager = relationship({
    ...self,
    schemaName: 'manager',
    name: 'Manager',
    reverseSchemaName: 'teamMembers',
    reverseName: 'Team members',
  })
  const members = relationship({
    ...self,
    schemaName: 'teamMembers',
    type: 'OneToMany',
    name: 'Team members',
    reverseSchemaName: 'manager',
    reverseName: 'Manager',
    reverseDescription: null,
  })
  const entities = { p: sampleEntity('p', 'Person', [manager, members]) }
  // Both rows belong to the same entity, so each takes the names as it sees them.
  const change: Server['change'] = (_method, { name, reverseName }, server) => {
    const renamed = [
      { ...manager, name: reverseName, reverseName: name },
      { ...members, name, reverseName },
    ]
    server.entities.p = { ...server.entities.p, eTag: '8', relationships: renamed }

    return Response.json(server.entities.p)
  }
  const view = await openRelationships({ id: 'p', server: { entities, change } })
  await button('Edit Team members').click()
  await input('What do you call the many people?', 'Name').fill('Reports')
  await input('What do you call the one person?', 'Name').fill('Lead')

  // Act
  await save().click()

  // Assert
  await expect.element(dialog()).not.toBeInTheDocument()
  expect(view.path('PUT')).toContain('/entities/p/relationships/teamMembers')
  expect(view.sent('PUT')).toMatchObject({ name: 'Reports', reverseName: 'Lead' })
  await expect.element(button('Edit Reports')).toBeVisible()
  await expect.element(button('Edit Lead')).toBeVisible()
})

test('EditRelationship_NameOfAnotherOne_IsRefusedNextToIt', async () => {
  // Arrange
  const other = relationship({ schemaName: 'payer', name: 'Payer', reverseName: 'Bills' })
  const view = await openEdit({ relationships: [relationship(), other] })

  // Act
  await input(onOrder, 'Name').fill('payer')

  // Assert
  await expect
    .element(input(onOrder, 'Name'))
    .toHaveAccessibleDescription(/Order already has a relationship called payer\./)
  await save().click()
  expect(view.requests('PUT')).toHaveLength(0)
})

test('EditRelationship_NameOfAnotherOneThere_IsRefusedNextToIt', async () => {
  // Arrange
  const mine = relationship()
  const theirs = relationship({ schemaName: 'x', entityId: 'd', name: 'Bills' })
  const own = relationship({ schemaName: 'ordersToPay', entityId: 'o', name: 'Orders to pay' })
  const entities = {
    o: sampleEntity('o', 'Order', [mine]),
    c: sampleEntity('c', 'Customer', [own, theirs]),
  }
  await openEdit({ server: { entities } })

  // Act
  await input(onCustomer, 'Name').fill('bills')

  // Assert
  await expect
    .element(input(onCustomer, 'Name'))
    .toHaveAccessibleDescription(/Customer already has a relationship called bills\./)
})

test('EditRelationship_TakenByTheTimeItIsSaved_ShowsItNextToTheName', async () => {
  // Arrange
  const message =
    '"Buyer", which is based on this entity, already has a relationship with this name.'
  const change = () => problem(409, 'RELATED_RELATIONSHIP_NAME_TAKEN', message)
  const view = await openEdit({ server: { change } })
  await input(onCustomer, 'Name').fill('Bills')

  // Act
  await save().click()

  // Assert
  await expect
    .element(input(onCustomer, 'Name'))
    .toHaveAccessibleDescription(/"Buyer", which is based on this entity, already has/)
  expect(view.notifier.error).not.toHaveBeenCalled()
})

test('EditRelationship_Outdated_KeepsWhatWasTypedAndTakesTheRest', async () => {
  // Arrange
  let isStale = true
  const change: Server['change'] = (_method, body, server) => {
    if (isStale) {
      isStale = false
      const theirs = relationship({ reverseName: 'Invoices' })
      server.entities.o = { ...server.entities.o, eTag: '9', relationships: [theirs] }

      return problem(409, 'CONFLICT')
    }

    return saves(_method, body, server)
  }
  const view = await openEdit({ server: { change } })
  await input(onOrder, 'Name').fill('Payer')
  await save().click()
  await expect.element(text('Not saved.')).toBeVisible()
  expect(view.notifier.error).not.toHaveBeenCalled()

  // Act
  await button('Load latest').click()

  // Assert
  await expect.element(input(onCustomer, 'Name')).toHaveValue('Invoices')
  await expect.element(input(onOrder, 'Name')).toHaveValue('Payer')
  await save().click()
  await expect.poll(() => view.requests('PUT')).toHaveLength(2)
  expect(view.sent('PUT')).toMatchObject({ eTag: '9', name: 'Payer' })
})

test('EditRelationship_RemovedByAnotherPerson_SaysSoAndCloses', async () => {
  // Arrange
  const change: Server['change'] = (_method, _body, server) => {
    server.entities.o = { ...server.entities.o, eTag: '9', relationships: [] }

    return problem(409, 'CONFLICT')
  }
  const view = await openEdit({ server: { change } })
  await input(onOrder, 'Name').fill('Payer')
  await save().click()

  // Act
  await button('Load latest').click()

  // Assert
  await expect.element(dialog()).not.toBeInTheDocument()
  expect(view.notifier.error).toHaveBeenCalledWith(
    'This relationship was removed',
    'Someone else removed it.',
  )
})

test('EditRelationship_LatestNotLoaded_SaysSo', async () => {
  // Arrange
  const change: Server['change'] = (_method, _body, server) => {
    delete server.entities.o
    return problem(409, 'CONFLICT')
  }
  const view = await openEdit({ server: { change } })
  await input(onOrder, 'Name').fill('Payer')
  await save().click()
  await expect.element(text('Not saved.')).toBeVisible()
  view.server.entities.o = sampleEntity('o', 'Order', [relationship()])
  view.fetch.mockImplementationOnce(async () => problem(403, 'FORBIDDEN'))

  // Act
  await button('Load latest').click()

  // Assert
  await expect
    .poll(() => view.notifier.error.mock.calls[0]?.[0])
    .toBe('The latest version was not loaded')
})

test('EditRelationship_Failed_SaysSoAndKeepsWhatWasTyped', async () => {
  // Arrange
  const view = await openEdit({ server: { change: () => problem(409, 'MODEL_BUSY') } })
  await input(onOrder, 'Name').fill('Payer')

  // Act
  await save().click()

  // Assert
  await expect
    .poll(() => view.notifier.error.mock.calls)
    .toEqual([['Could not save the relationship', 'Refused.']])
  await expect.element(input(onOrder, 'Name')).toHaveValue('Payer')
  expect(page.getByText('Not saved.').query()).toBeNull()
})

test('EditRelationship_Closed_ForgetsWhatWasTyped', async () => {
  // Arrange
  await openEdit()
  await input(onOrder, 'Name').fill('Payer')

  // Act
  await button('Cancel').click()

  // Assert
  await expect.element(dialog()).not.toBeInTheDocument()
  await expect.element(button('Edit Billing customer')).toHaveFocus()
  await button('Edit Billing customer').click()
  await expect.element(input(onOrder, 'Name')).toHaveValue('Billing customer')
})

test('EditRelationship_ClosedWhileSaving_SaysItMayStillBeSaved', async () => {
  // Arrange
  const view = await openEdit({ server: { change: () => new Promise<Response>(() => {}) } })
  await input(onOrder, 'Name').fill('Payer')
  vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout', 'Date'] })
  await save().click()
  await expect.element(input(onOrder, 'Name')).toBeDisabled()
  await vi.advanceTimersByTimeAsync(4000)
  vi.useRealTimers()

  // Act
  await button('Cancel').click()

  // Assert
  await expect.element(dialog()).not.toBeInTheDocument()
  expect(view.notifier.error).toHaveBeenCalledWith(mayBeDone)
})

test('EditRelationship_RefusedNameChangedButNothingSent_DoesNotRefuseTheNewOne', async () => {
  // Arrange
  const change = () => problem(409, 'RELATIONSHIP_NAME_TAKEN', 'Order already has it.')
  const view = await openEdit({ server: { change } })
  await input(onOrder, 'Name').fill('Payer')
  await save().click()
  await expect.element(input(onOrder, 'Name')).toHaveAccessibleDescription(/already has/)
  await input(onOrder, 'Name').fill('Invoices')
  await input(onCustomer, 'Name').fill('')

  // Act
  await save().click()

  // Assert
  await expect.element(input(onCustomer, 'Name')).toHaveAccessibleDescription(/Name is required\./)
  await expect.element(input(onOrder, 'Name')).not.toHaveAccessibleDescription(/already has/)
  expect(view.requests('PUT')).toHaveLength(1)
})

test('EditRelationship_Saved_AsksAgainForTheOtherEntity', async () => {
  // Arrange
  const view = await openEdit()
  const other = ['blueprints/getEntity', 'acme', { workspace: 'acme', id: 'c' }]
  const state = () => view.queryClient.getQueryState(other)
  await expect.poll(() => state()?.status).toBe('success')
  await input(onOrder, 'Name').fill('Payer')

  // Act
  await save().click()

  // Assert
  await expect
    .poll(() => state()?.isInvalidated === true || (state()?.dataUpdateCount ?? 0) > 1)
    .toBe(true)
})

test.each(['light', 'dark'])('EditRelationship_Phone%s_FitsTheScreen', async (theme) => {
  // Arrange
  await page.viewport(390, 700)
  document.documentElement.classList.toggle('dark', theme === 'dark')

  // Act
  await openEdit()

  // Assert
  await expect.element(save()).toBeInViewport()
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(390)
  document.documentElement.classList.remove('dark')
})

const customerKey = ['blueprints/getEntity', 'acme', { workspace: 'acme', id: 'c' }]

test('EditRelationship_OtherEntityNowRefused_DropsWhatWasReadOfIt', async () => {
  // Arrange
  const theirs = relationship({ schemaName: 'x', entityId: 'd', name: 'Bills' })
  const entities = {
    o: sampleEntity('o', 'Order', [relationship()]),
    c: sampleEntity('c', 'Customer', [theirs]),
  }
  const view = await openEdit({ server: { entities } })
  await input(onCustomer, 'Name').fill('Bills')
  await expect.element(input(onCustomer, 'Name')).toHaveAccessibleDescription(/already has/)
  view.fetch.mockImplementationOnce(async () => problem(403, 'FORBIDDEN'))

  // Act
  await view.queryClient.refetchQueries({ queryKey: customerKey, exact: true })

  // Assert
  await expect.element(input(onCustomer, 'Name')).not.toHaveAccessibleDescription(/already has/)
})

test('EditRelationship_NameTheOtherEntityNoLongerUses_IsNotRefused', async () => {
  // Arrange
  const stale = relationship({
    schemaName: 'payer',
    name: 'Payer',
    reverseSchemaName: 'bills',
    reverseName: 'Bills',
  })
  const view = await openEdit({ relationships: [relationship(), stale] })
  await expect.poll(() => view.queryClient.getQueryState(customerKey)?.status).toBe('success')

  // Act
  await input(onCustomer, 'Name').fill('Bills')

  // Assert
  await expect.element(input(onCustomer, 'Name')).toHaveValue('Bills')
  await expect.element(input(onCustomer, 'Name')).not.toHaveAccessibleDescription(/already has/)
})
