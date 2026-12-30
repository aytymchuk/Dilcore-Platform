import { beforeEach, expect, test } from 'vitest'
import { page } from 'vitest/browser'

import '@/shared/styles/global.css'

import { asked, create, entity, link, pageBody, renderList, rows } from './listSamples'

const customer = entity('Customer', {
  tags: ['sales', 'billing'],
  fieldCount: 12,
  connectsTo: ['Order', 'Address book'],
})
const contact = entity('Contact', { description: null, fieldCount: 1, baseOnly: true })
const both = () => pageBody([customer, contact])

beforeEach(async () => {
  await page.viewport(1024, 700)
})

test('EntityList_WithEntities_ShowsWhatEachOneHolds', async () => {
  // Act
  const { fetch } = await renderList({ respond: both })

  // Assert
  await expect.element(page.getByRole('heading', { name: 'Entities' })).toBeVisible()
  const first = rows().first()
  await expect.element(first.getByText('customer', { exact: true })).toBeVisible()
  await expect.element(first.getByText('About Customer')).toBeVisible()
  await expect.element(first.getByText('Connects to Order, Address book')).toBeVisible()
  await expect.element(first.getByText('12 fields · sales, billing')).toBeVisible()
  await expect.element(page.getByText('2 entities')).toBeVisible()
  expect(asked(fetch)).toEqual(['/bff/workspaces/acme/entities?page=1'])
})

test('EntityList_UsedOnlyAsABase_IsMarkedAndShowsNoConnections', async () => {
  // Act
  await renderList({ respond: () => pageBody([contact]) })

  // Assert
  await expect.element(rows().getByText('Base only')).toBeVisible()
  await expect.element(rows().getByText('1 field', { exact: true })).toBeVisible()
  await expect.element(page.getByText('1 entity', { exact: true })).toBeVisible()
  expect(
    rows()
      .getByText(/Connects/)
      .query(),
  ).toBeNull()
})

test('EntityList_WithoutAnyViewOnly_ShowsTheEmptyPageWithoutButtons', async () => {
  // Act
  await renderList({ respond: () => pageBody([]), isViewOnly: true, create })

  // Assert
  const title = page.getByRole('heading', { name: 'Nothing to keep track of yet' })
  await expect.element(title).toBeVisible()
  expect(page.getByRole('button').elements()).toHaveLength(0)
  expect(page.getByRole('heading', { name: 'Entities' }).query()).toBeNull()
})

test('EntityList_WithoutAny_AsksWhatToKeepTrackOfWithOneButton', async () => {
  // Act
  await renderList({ respond: () => pageBody([]), create })

  // Assert
  const title = page.getByRole('heading', { name: 'What do you want to keep track of?' })
  await expect.element(title).toBeVisible()
  await expect
    .element(page.getByText('Start with one thing. You add its fields next.'))
    .toBeVisible()
  expect(page.getByRole('button').elements()).toHaveLength(1)
  expect(page.getByRole('textbox').query()).toBeNull()
})

test('EntityList_WithEntities_HasTheButtonAndLinksEachToItsPage', async () => {
  // Act
  await renderList({ create, respond: both })

  // Assert
  await expect.element(page.getByRole('button', { name: 'Create entity' })).toBeVisible()
  await expect.element(link('Customer')).toHaveAttribute('href', '/id-Customer')
})

test.each([true, false])('EntityList_ViewOnly%s_SaysSoOnlyThen', async (isViewOnly) => {
  // Act
  await renderList({ isViewOnly, respond: both })

  // Assert
  await expect.element(rows().first()).toBeVisible()
  const note = page.getByText('You can look around here.', { exact: false })
  expect(note.query() !== null).toBe(isViewOnly)
})

test('EntityList_OnePage_HasNoPager', async () => {
  // Act
  await renderList({ respond: both })

  // Assert
  await expect.element(rows().first()).toBeVisible()
  expect(page.getByRole('navigation', { name: 'Pages' }).query()).toBeNull()
})

test('EntityList_Next_AsksForThatPageAndKeepsItInTheAddress', async () => {
  // Arrange
  const { fetch, router } = await renderList({ respond: () => pageBody([customer], 41) })
  await expect.element(page.getByRole('button', { name: 'Previous' })).toBeDisabled()

  // Act
  await link('Next').click()

  // Assert
  await expect.element(page.getByText('Page 2 of 3')).toBeVisible()
  expect(router.state.location.search).toBe('?page=2')
  expect(asked(fetch)).toContain('/bff/workspaces/acme/entities?page=2')
})

test('EntityList_AddressWithAPage_ShowsItAndGoesBack', async () => {
  // Arrange
  const respond = () => pageBody([customer], 41)
  const { router } = await renderList({ respond, at: '/?page=3' })
  await expect.element(page.getByRole('button', { name: 'Next' })).toBeDisabled()

  // Act
  await link('Previous').click()

  // Assert
  await expect.element(page.getByText('Page 2 of 3')).toBeVisible()
  expect(router.state.location.search).toBe('?page=2')
})

test.each(['/?page=two', '/?page=0', '/?page=1.5'])(
  'EntityList_%s_ShowsTheFirstPage',
  async (at) => {
    // Act
    const { fetch } = await renderList({ at, respond: both })

    // Assert
    await expect.element(rows().first()).toBeVisible()
    expect(asked(fetch)).toEqual(['/bff/workspaces/acme/entities?page=1'])
  },
)

test('EntityList_PageAfterTheLast_GoesToTheLast', async () => {
  // Arrange
  const respond = (path: string) => pageBody(path.endsWith('page=9') ? [] : [customer], 21)

  // Act
  const { router } = await renderList({ respond, at: '/?page=9' })

  // Assert
  await expect.element(page.getByText('Page 2 of 2')).toBeVisible()
  expect(router.state.location.search).toBe('?page=2')
})

test('EntityList_Refused_ShowsAccessDenied', async () => {
  // Act
  await renderList({ respond: () => Response.json({ errorCode: 'FORBIDDEN' }, { status: 403 }) })

  // Assert
  await expect.element(page.getByRole('heading', { name: 'Access denied' })).toBeVisible()
})

test('EntityList_FailedLoad_SaysThatTheEntitiesDidNotLoad', async () => {
  // Act
  await renderList({ respond: () => Response.json({}, { status: 500 }) })

  // Assert
  const title = page.getByRole('heading', { name: 'Entities could not be loaded' })
  await expect.element(title).toBeVisible()
})

test.each(['light', 'dark'])('EntityList_Phone%s_FitsTheScreen', async (theme) => {
  // Arrange
  await page.viewport(390, 700)
  document.documentElement.classList.toggle('dark', theme === 'dark')
  const long = entity('x'.repeat(128), { connectsTo: ['y'.repeat(128)], tags: ['z'.repeat(64)] })

  // Act
  await renderList({ respond: () => pageBody([long], 41) })

  // Assert
  await expect.element(rows().first()).toBeVisible()
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(390)
  document.documentElement.classList.remove('dark')
})

test('EntityList_EntityInBetween_SaysWhatItConnectsInPlaceOfConnectsTo', async () => {
  // Arrange
  const between = entity('Order product', {
    connectsTo: ['Order', 'Product'],
    connects: ['Order', 'Product'],
  })

  // Act
  await renderList({ respond: () => pageBody([between]) })

  // Assert
  await expect.element(rows().first().getByText('Connects Order and Product')).toBeVisible()
  expect(page.getByText(/Connects to/).query()).toBeNull()
})
