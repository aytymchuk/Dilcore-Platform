import { beforeEach, expect, test, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'

import { mayBeDone } from '@/shared/mediator/errorToastBehavior'
import '@/shared/styles/global.css'

import {
  button,
  dialog,
  heading,
  heldBack,
  input,
  openRelationships,
  problem,
  relationship,
  sampleEntity,
  type Server,
  text,
} from './relationshipSamples'

const agreement = () =>
  page.getByRole('checkbox', { name: 'I understand that this cannot be undone' })
const remove = () => button('Remove from both entities')

beforeEach(async () => {
  await page.viewport(1024, 800)
})

const removes: Server['change'] = (_method, _body, server) => {
  server.entities.o = { ...server.entities.o, eTag: '8', relationships: [] }

  return Response.json({ schemaName: 'billingCustomer' })
}

async function askToRemove(options: Parameters<typeof openRelationships>[0] = {}) {
  const view = await openRelationships({
    relationships: [relationship()],
    ...options,
    server: { change: removes, ...options.server },
  })
  await button('Edit Billing customer').click()
  await button('Remove relationship').click()

  return view
}

test('RemoveRelationship_Asked_NamesWhatDisappears', async () => {
  // Arrange
  const view = await askToRemove()

  // Act & Assert
  await expect.element(heading('Remove Billing customer?')).toBeVisible()
  await expect
    .element(dialog())
    .toHaveAccessibleDescription(
      'Billing customer disappears from Order. Orders to pay also disappears from Customer. Projections that use this relationship stop working.',
    )
  await expect.element(remove()).toHaveAttribute('aria-disabled', 'true')
  await remove().click({ force: true })
  expect(view.requests('DELETE')).toHaveLength(0)
})

test('RemoveRelationship_Kept_GoesBackWithWhatWasTyped', async () => {
  // Arrange
  await openRelationships({ relationships: [relationship()] })
  await button('Edit Billing customer').click()
  await input('On Order it is called', 'Name').fill('Payer')
  await button('Remove relationship').click()
  await agreement().click()

  // Act
  await button('Keep relationship').click()

  // Assert
  await expect.element(input('On Order it is called', 'Name')).toHaveValue('Payer')
  await button('Remove relationship').click()
  await expect.element(agreement()).not.toBeChecked()
})

test('RemoveRelationship_EscapeInTheQuestion_GoesBackToTheRelationship', async () => {
  // Arrange
  await askToRemove()

  // Act
  await userEvent.keyboard('{Escape}')

  // Assert
  await expect.element(heading('Edit relationship')).toBeVisible()
})

test('RemoveRelationship_Agreed_RemovesItAndReloads', async () => {
  // Arrange
  const view = await askToRemove()
  await agreement().click()

  // Act
  await remove().click()

  // Assert
  await expect.element(heading('Connect Order to other entities')).toBeVisible()
  await expect.element(dialog()).not.toBeInTheDocument()
  expect(view.path('DELETE')).toBe('/bff/workspaces/acme/entities/o/relationships/billingCustomer')
  expect(view.notifier.success).toHaveBeenCalledWith('Relationship removed', 'Billing customer')
  expect(view.onChanged).toHaveBeenCalled()
  await expect.element(button('Add relationship')).toHaveFocus()
  await expect.poll(() => view.requests('GET').length).toBeGreaterThan(1)
})

test('RemoveRelationship_ToItself_RemovesBothRows', async () => {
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
  })
  const entities = { p: sampleEntity('p', 'Person', [manager, members]) }
  const change = () =>
    new Response(JSON.stringify({ schemaName: 'teamMembers' }), {
      headers: { 'Content-Type': 'application/json' },
    })
  const view = await openRelationships({ id: 'p', server: { entities, change } })
  await button('Edit Team members').click()
  await button('Remove relationship').click()
  await expect
    .element(dialog())
    .toHaveAccessibleDescription(
      'Team members disappears from Person. Manager also disappears from Person. Projections that use this relationship stop working.',
    )
  await agreement().click()
  // The reload is held back, so that only the removal itself can take the rows away.
  const reload = heldBack<void>()
  const answer = view.fetch.getMockImplementation() as typeof fetch
  view.fetch.mockImplementation(async (input, init) => {
    if (init?.method === 'GET') {
      await reload.promise
    }

    return answer(input, init)
  })

  // Act
  await button('Remove both sides').click()

  // Assert
  await expect.element(dialog()).not.toBeInTheDocument()
  await expect.element(button('Edit Team members')).not.toBeInTheDocument()
  await expect.element(button('Edit Manager')).not.toBeInTheDocument()
  view.server.entities.p = sampleEntity('p', 'Person')
  reload.resolve()
  await expect.poll(() => view.queryClient.isFetching()).toBe(0)
  await expect.element(heading('Connect Person to other entities')).toBeVisible()
})

test('RemoveRelationship_OtherSideMissing_RemovesThisOne', async () => {
  // Arrange
  const half = relationship({ reverseName: null, reverseSchemaName: null })
  const view = await askToRemove({ relationships: [half] })
  await expect
    .element(dialog())
    .toHaveAccessibleDescription(
      'Billing customer disappears from Order. Projections that use this relationship stop working.',
    )
  await agreement().click()

  // Act
  await button('Remove relationship').click()

  // Assert
  await expect.poll(() => view.requests('DELETE')).toHaveLength(1)
})

test.each([
  [403, 'FORBIDDEN', 'Access denied'],
  [409, 'MODEL_BUSY', 'Could not remove the relationship'],
])('RemoveRelationship_Refused%i_SaysSoAndStaysOpen', async (status, code, title) => {
  // Arrange
  const view = await askToRemove({ server: { change: () => problem(status, code) } })
  await agreement().click()

  // Act
  await remove().click()

  // Assert
  await expect.poll(() => view.notifier.error.mock.calls[0]?.[0]).toBe(title)
  await expect.element(heading('Remove Billing customer?')).toBeVisible()
  await expect.element(agreement()).toBeChecked()
})

test('RemoveRelationship_KeptWhileRemoving_SaysItMayStillBeRemoved', async () => {
  // Arrange
  const view = await askToRemove({ server: { change: () => new Promise<Response>(() => {}) } })
  await agreement().click()
  vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout', 'Date'] })
  await remove().click()
  await expect.element(button('Keep relationship')).toBeDisabled()
  await vi.advanceTimersByTimeAsync(4000)
  vi.useRealTimers()

  // Act
  await button('Keep relationship').click()

  // Assert
  await expect.element(heading('Edit relationship')).toBeVisible()
  expect(view.notifier.error).toHaveBeenCalledWith(mayBeDone)
})

test('RemoveRelationship_AlreadyRemoved_ReloadsAndCloses', async () => {
  // Arrange
  const change: Server['change'] = (_method, _body, server) => {
    server.entities.o = { ...server.entities.o, eTag: '9', relationships: [] }

    return problem(404, 'NOT_FOUND')
  }
  const view = await askToRemove({ server: { change } })
  await agreement().click()

  // Act
  await remove().click()

  // Assert
  await expect.element(dialog()).not.toBeInTheDocument()
  await expect.element(heading('Connect Order to other entities')).toBeVisible()
  await expect.poll(() => view.requests('GET').length).toBeGreaterThan(1)
})

test('RemoveRelationship_Phone_FitsTheScreen', async () => {
  // Arrange
  await page.viewport(390, 700)

  // Act
  await askToRemove()

  // Assert
  await expect.element(remove()).toBeInViewport()
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(390)
})

test('RemoveRelationship_EntityChangedMeanwhile_KeepsTheChange', async () => {
  // Arrange
  const answer = heldBack<Response>()
  const view = await askToRemove({ server: { change: () => answer.promise } })
  await agreement().click()
  await remove().click()
  await expect.poll(() => view.requests('DELETE')).toHaveLength(1)
  // It arrived while the removal was under way. The reload after it never does.
  view.fetch.mockImplementation(() => new Promise<Response>(() => {}))
  const added = relationship({ schemaName: 'payer', name: 'Payer', reverseSchemaName: 'pays' })
  const key = ['blueprints/getEntity', 'acme', { workspace: 'acme', id: 'o' }]
  view.queryClient.setQueryData(key, sampleEntity('o', 'Order', [relationship(), added]))

  // Act
  answer.resolve(Response.json({ schemaName: 'billingCustomer' }))

  // Assert
  await expect.element(dialog()).not.toBeInTheDocument()
  await expect.element(button('Edit Payer')).toBeVisible()
  await expect.element(button('Edit Billing customer')).not.toBeInTheDocument()
})

test('RemoveRelationship_WithDerived_SaysWhoLosesIt', async () => {
  // Arrange
  const entity = {
    ...sampleEntity('o', 'Order', [relationship()]),
    derived: [
      { id: 'r', name: 'Rush order' },
      { id: 'w', name: 'Web order' },
    ],
  }

  // Act
  await askToRemove({ server: { entities: { o: entity, c: sampleEntity('c', 'Customer') } } })

  // Assert
  await expect
    .element(dialog())
    .toHaveAccessibleDescription(/ Rush order and Web order are based on Order and lose it too\.$/)
})

test('RemoveRelationship_OtherEntityWithDerived_SaysWhoLosesItsSide', async () => {
  // Arrange
  const other = {
    ...sampleEntity('c', 'Customer'),
    derived: [{ id: 'v', name: 'Vip', relationships: [] }],
  }

  // Act
  await askToRemove({
    server: { entities: { o: sampleEntity('o', 'Order', [relationship()]), c: other } },
  })

  // Assert
  await expect
    .element(dialog())
    .toHaveAccessibleDescription(/ Vip is based on Customer and loses Orders to pay\.$/)
})

test('RemoveRelationship_OtherEntityNotRead_SaysSoAndAsksAgain', async () => {
  // Arrange
  const entities = { o: sampleEntity('o', 'Order', [relationship()]) }
  const view = await askToRemove({ server: { entities } })
  const unchecked = text(
    'Could not check whether anything is based on Customer. It would lose Orders to pay too.',
  )
  await expect.element(unchecked).toBeVisible()
  const derived = [{ id: 'v', name: 'Vip', relationships: [] }]
  Object.assign(view.server.entities, { c: { ...sampleEntity('c', 'Customer'), derived } })

  // Act
  await button('Check again').click()

  // Assert
  await expect.element(dialog()).toHaveAccessibleDescription(/ Vip is based on Customer and/)
  await expect.element(unchecked).not.toBeInTheDocument()
})

test('RemoveRelationship_OtherEntityNotReadAgain_SaysSoBesideWhatIsKnown', async () => {
  // Arrange
  const derived = [{ id: 'v', name: 'Vip', relationships: [] }]
  const other = { ...sampleEntity('c', 'Customer'), derived }
  const entities = { o: sampleEntity('o', 'Order', [relationship()]), c: other }
  const view = await openRelationships({ server: { entities } })
  await button('Edit Billing customer').click()
  await expect
    .poll(() => view.fetch.mock.calls.some(([url]) => String(url).endsWith('/c')))
    .toBe(true)
  delete (view.server.entities as Partial<typeof entities>).c

  // Act
  await button('Remove relationship').click()

  // Assert
  await expect.element(button('Check again')).toBeVisible()
  await expect.element(dialog()).toHaveAccessibleDescription(/ Vip is based on Customer and/)
})
