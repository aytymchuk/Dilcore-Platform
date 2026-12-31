import { beforeEach, expect, test } from 'vitest'
import { page } from 'vitest/browser'

import '@/shared/styles/global.css'

import {
  button,
  dialog,
  heading,
  openRelationships,
  relationship,
  sampleEntity,
  text,
} from './relationshipSamples'
import type { Relationship } from './relationships'

const delivery = relationship({
  schemaName: 'delivery',
  type: 'OneToOne',
  entityId: 'd',
  entityName: 'Delivery',
  name: 'Delivery',
  description: null,
})

const rows = () => page.getByRole('listitem')

beforeEach(async () => {
  await page.viewport(1024, 800)
  document.documentElement.classList.remove('dark')
})

test('RelationshipsSection_WithRelationships_ShowsARowForEach', async () => {
  // Act
  await openRelationships({ relationships: [relationship(), delivery] })

  // Assert
  await expect.element(heading('Relationships')).toBeVisible()
  await expect
    .element(rows().nth(0).getByText('Billing customer', { exact: true }).first())
    .toBeVisible()
  await expect.element(rows().nth(0).getByText('billingCustomer', { exact: true })).toBeVisible()
  await expect.element(rows().nth(0).getByText('Who receives the invoice')).toBeVisible()
  await expect.element(rows().nth(0)).toMatchTextContent(/Each order belongs to one customer/)
  await expect.element(rows().nth(1)).toMatchTextContent(/Each order has one delivery/)
  await expect.element(button('Edit Billing customer')).toBeVisible()
  await expect.element(button('Add relationship')).toBeVisible()
})

test('RelationshipsSection_RelatedEntityPressed_OpensItsRelationships', async () => {
  // Arrange
  const { router } = await openRelationships({ relationships: [relationship()] })

  // Act
  await page.getByRole('link', { name: 'customer' }).click()

  // Assert
  await expect.element(heading('Customer')).toBeVisible()
  expect(router.state.location.pathname).toBe('/entities/c/relationships')
  await expect.element(heading('Connect Customer to other entities')).toBeVisible()
})

test('RelationshipsSection_ToItself_ShowsBothSides', async () => {
  // Arrange
  const self = { entityId: 'p', entityName: 'Person', description: null }
  const manager = relationship({ ...self, schemaName: 'manager', name: 'Manager' })
  const members = relationship({
    ...self,
    schemaName: 'teamMembers',
    name: 'Team members',
    type: 'OneToMany',
  })

  // Act
  await openRelationships({
    id: 'p',
    server: { entities: { p: sampleEntity('p', 'Person', [manager, members]) } },
  })

  // Assert
  await expect.element(rows().nth(0)).toMatchTextContent(/Each person belongs to one other person/)
  await expect.element(rows().nth(1)).toMatchTextContent(/Each person can have many other people/)
})

test('RelationshipsSection_OtherSideMissing_SaysSoAndCanOnlyRemove', async () => {
  // Arrange
  const half = relationship({ reverseSchemaName: null, reverseName: null })
  await openRelationships({ relationships: [half] })
  await expect
    .element(rows().getByText('The other side is missing.', { exact: false }))
    .toBeVisible()

  // Act
  await button('Edit Billing customer').click()

  // Assert
  await expect.element(dialog().getByRole('button', { name: 'Remove relationship' })).toBeVisible()
  expect(page.getByRole('textbox').query()).toBeNull()
})

test('RelationshipsSection_OtherEntityUnknown_ShowsNoSentenceOrLink', async () => {
  // Arrange
  const lost = relationship({ entityName: null, name: null, reverseName: null })

  // Act
  await openRelationships({ relationships: [lost] })

  // Assert
  await expect.element(text('The other entity could not be found.')).toBeVisible()
  await expect.element(button('Edit billingCustomer')).toBeVisible()
  expect(rows().getByRole('link').query()).toBeNull()
})

test('RelationshipsSection_None_SaysWhatTheyAreForAndOffersToAdd', async () => {
  // Arrange
  await openRelationships()
  await expect.element(heading('Connect Order to other entities')).toBeVisible()
  await expect
    .element(text('Relationships let people see connected records together.'))
    .toBeVisible()

  // Act
  await button('Add relationship').click()

  // Assert
  await expect.element(dialog()).toBeVisible()
})

test('RelationshipsSection_ViewOnly_OffersNoChanges', async () => {
  // Act
  await openRelationships({ relationships: [relationship()], isViewOnly: true })

  // Assert
  await expect.element(page.getByRole('listitem').getByText('Billing customer')).toBeVisible()
  expect(page.getByRole('button').elements()).toEqual([button('Full screen').element()])
})

test('RelationshipsSection_ViewOnlyWithoutAny_DoesNotOfferToAdd', async () => {
  // Act
  await openRelationships({ isViewOnly: true })

  // Assert
  await expect.element(heading('Connect Order to other entities')).toBeVisible()
  expect(page.getByRole('button').elements()).toHaveLength(0)
})

test.each(['light', 'dark'])('RelationshipsSection_Phone%s_FitsTheScreen', async (theme) => {
  // Arrange
  await page.viewport(390, 700)
  document.documentElement.classList.toggle('dark', theme === 'dark')
  const long = relationship({
    name: 'x'.repeat(128),
    schemaName: 'y'.repeat(64),
    entityName: 'z'.repeat(128),
    description: 'w'.repeat(200),
  })

  // Act
  await openRelationships({ relationships: [long] })

  // Assert
  await expect.element(button('Add relationship')).toBeVisible()
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(390)
})

const through = relationship({
  schemaName: 'products',
  type: 'OneToMany',
  entityId: 'op',
  entityName: 'Order product',
  name: 'Products',
  leadsTo: { entityId: 'r', entityName: 'Product' },
})

test('RelationshipsSection_ThroughAnEntityInBetween_SaysWhatItLeadsTo', async () => {
  // Act
  await openRelationships({ relationships: [through] })

  // Assert
  await expect
    .element(rows().first())
    .toMatchTextContent(/Each order can have many products, through Order product/)
  await expect
    .element(page.getByRole('link', { name: 'products', exact: true }))
    .toHaveAttribute('href', '/entities/r/relationships')
  await expect
    .element(page.getByRole('link', { name: 'Order product', exact: true }))
    .toHaveAttribute('href', '/entities/op/relationships')
  await expect.element(button('Edit Products')).toBeVisible()
})

test('RelationshipsSection_ThroughAnEntityToItself_SaysOther', async () => {
  // Arrange
  const self = { ...through, leadsTo: { entityId: 'o', entityName: 'Order' } }

  // Act
  await openRelationships({ relationships: [self] })

  // Assert
  await expect
    .element(rows().first())
    .toMatchTextContent(/Each order can have many other orders, through Order product/)
})

const company = relationship({ schemaName: 'company', entityId: 'd', entityName: 'Delivery' })
const based = (more = {}) => ({
  ...sampleEntity('o', 'Order'),
  bases: [{ id: 'c', name: 'Contact', fields: [], relationships: [{ ...company, ...more }] }],
})
const withBase = (own: Relationship[] = [], isViewOnly = false) =>
  openRelationships({
    isViewOnly,
    server: {
      entities: {
        o: { ...based(), relationships: own },
        c: sampleEntity('c', 'Contact'),
        d: sampleEntity('d', 'Delivery'),
      },
    },
  })

test('RelationshipsSection_Inherited_ShowsThemWithTheBaseAndNoEdit', async () => {
  // Act: the same schema name on both is shown twice.
  await withBase([relationship({ schemaName: 'company' })])

  // Assert
  const inherited = rows().nth(1)
  await expect.element(inherited.getByText('From Contact', { exact: true })).toBeVisible()
  await expect.element(inherited).toMatchTextContent(/Each contact belongs to one delivery/)
  expect(inherited.getByRole('button').query()).toBeNull()
  expect(
    rows()
      .nth(0)
      .getByText(/^From /)
      .query(),
  ).toBeNull()
  await expect.element(button('Edit Billing customer')).toBeVisible()
})

test('RelationshipsSection_OnlyInherited_ShowsThemAndWhereTheyAreChanged', async () => {
  // Arrange
  const { router } = await withBase()
  const line = text('Relationships from Contact are changed on Contact.')
  await expect.element(line).toBeVisible()
  expect(heading('Connect Order to other entities').query()).toBeNull()
  await expect.element(button('Add relationship')).toBeVisible()

  // Act
  await line.getByRole('link', { name: 'Contact' }).click()

  // Assert
  await expect.poll(() => router.state.location.pathname).toBe('/entities/c/relationships')
})

test('RelationshipsSection_ViewOnlyOnAPhoneWithInherited_OffersNoChanges', async () => {
  // Arrange
  await page.viewport(390, 800)

  // Act
  await withBase([], true)

  // Assert
  await expect.element(text('From Contact')).toBeVisible()
  expect(page.getByRole('button').query()).toBeNull()
})
