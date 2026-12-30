import { beforeEach, expect, test } from 'vitest'
import { page, userEvent } from 'vitest/browser'

import '@/shared/styles/global.css'

import { asked, entity, link, pageBody, renderList, rows } from './listSamples'

const base = '/bff/workspaces/acme/entities'
const customer = entity('Customer')
const tags = ['sales', 'stock']

const search = () => page.getByRole('searchbox', { name: 'Search entities' })
const tagsButton = () => page.getByRole('button', { name: /^Tags/ })
const tagItem = (name: string) => page.getByRole('menuitemcheckbox', { name })
const baseOnly = () => page.getByRole('button', { name: 'Base only' })
const heading = (name: string) => page.getByRole('heading', { name })

// Nothing matches anything but the whole list.
function onlyUnfiltered(path: string) {
  return path === `${base}?page=1` ? pageBody([customer]) : pageBody([], 0, true)
}

beforeEach(async () => {
  await page.viewport(1024, 700)
})

test('EntityList_Typing_SearchesFromTheFirstPageAndKeepsTheFocus', async () => {
  // Arrange
  const respond = () => pageBody([customer], 41)
  const { fetch, router } = await renderList({ respond, at: '/?page=2' })
  await expect.element(rows().first()).toBeVisible()

  // Act
  await search().fill('cust')

  // Assert
  await expect.poll(() => router.state.location.search).toBe('?page=1&search=cust')
  await expect.poll(() => asked(fetch).at(-1)).toBe(`${base}?page=1&search=cust`)
  await expect.element(search()).toHaveFocus()
})

test('EntityList_ChoosingTags_AsksForAnyOfThemAndCountsThem', async () => {
  // Arrange
  const { fetch, router } = await renderList({ tags })
  await tagsButton().click()

  // Act
  await tagItem('sales').click()
  await tagItem('stock').click()

  // Assert
  await expect.element(tagItem('stock')).toHaveAttribute('aria-checked', 'true')
  expect(router.state.location.search).toBe('?page=1&tag=sales&tag=stock')
  await expect.poll(() => asked(fetch).at(-1)).toBe(`${base}?page=1&tag=sales&tag=stock`)
  await userEvent.keyboard('{Escape}')
  await expect.element(page.getByRole('button', { name: 'Tags (2)' })).toBeVisible()
})

test('EntityList_ChosenTagNoEntityHasAnyMore_CanStillBeCleared', async () => {
  // Arrange
  const { router } = await renderList({ at: '/?tag=gone' })
  await tagsButton().click()

  // Act
  await tagItem('gone').click()

  // Assert
  await expect.poll(() => router.state.location.search).toBe('?page=1')
})

test('EntityList_WorkspaceWithoutTags_HasNoTagsMenu', async () => {
  // Act
  await renderList()

  // Assert
  await expect.element(baseOnly()).toBeVisible()
  expect(tagsButton().query()).toBeNull()
})

test('EntityList_BaseOnly_IsPressedAndKeptInTheAddress', async () => {
  // Arrange
  const { fetch, router } = await renderList()
  await expect.element(baseOnly()).toHaveAttribute('aria-pressed', 'false')

  // Act
  await baseOnly().click()

  // Assert
  await expect.element(baseOnly()).toHaveAttribute('aria-pressed', 'true')
  expect(router.state.location.search).toBe('?page=1&baseOnly=true')
  await expect.poll(() => asked(fetch).at(-1)).toBe(`${base}?page=1&baseOnly=true`)
})

test('EntityList_AddressWithSearchAndFilters_ShowsThemAndKeepsThemWhenPaging', async () => {
  // Arrange
  const at = '/?page=2&search=cu&tag=sales&baseOnly=true'
  const respond = () => pageBody([customer], 41)
  const { router } = await renderList({ respond, at, tags })

  // Assert
  await expect.element(search()).toHaveValue('cu')
  await expect.element(baseOnly()).toHaveAttribute('aria-pressed', 'true')
  await expect.element(page.getByRole('button', { name: 'Tags (1)' })).toBeVisible()

  // Act
  await link('Next').click()

  // Assert
  await expect.poll(() => router.state.location.search).toBe(at.slice(1).replace('2', '3'))
})

test('EntityList_GoingBack_PutsTheEarlierSearchInTheBox', async () => {
  // Arrange
  const { router } = await renderList({ at: '/?search=one' })
  await expect.element(search()).toHaveValue('one')
  await router.navigate('/?search=two')
  await expect.element(search()).toHaveValue('two')

  // Act
  await router.navigate(-1)

  // Assert
  await expect.element(search()).toHaveValue('one')
})

test.each([
  [
    '/?search=zzz',
    'Nothing matches “zzz”',
    'Check the spelling, or search for another word.',
    'Clear search',
  ],
  [
    '/?baseOnly=true',
    'Nothing matches these filters',
    'Remove a filter or search for another word.',
    'Clear all',
  ],
  [
    '/?search=zzz&tag=sales',
    'Nothing matches “zzz”',
    'Remove a filter or search for another word.',
    'Clear all',
  ],
])('EntityList_%s_SaysThatNothingMatchesAndClears', async (at, title, hint, clear) => {
  // Arrange
  const { router } = await renderList({ respond: onlyUnfiltered, at, tags })
  await expect.element(heading(title)).toBeVisible()
  await expect.element(page.getByText(hint)).toBeVisible()
  await expect.element(search()).toBeVisible()

  // Act
  await page.getByRole('button', { name: clear }).click()

  // Assert
  await expect.element(rows().first()).toBeVisible()
  expect(router.state.location.search).toBe('?page=1')
  await expect.element(search()).toHaveValue('')
  await expect.element(search()).toHaveFocus()
})

test('EntityList_NothingMatchesAFarPage_GoesToTheFirst', async () => {
  // Act
  const { router } = await renderList({ respond: onlyUnfiltered, at: '/?page=4&search=zzz' })

  // Assert
  await expect.element(heading('Nothing matches “zzz”')).toBeVisible()
  expect(router.state.location.search).toBe('?page=1&search=zzz')
})

test('EntityList_WithoutAnyEntity_HasNoSearchEvenWithFiltersInTheAddress', async () => {
  // Arrange
  const respond = () => pageBody([], 0, false)

  // Act
  await renderList({ respond, at: '/?search=zzz&tag=sales', tags })

  // Assert
  await expect.element(heading('What do you want to keep track of?')).toBeVisible()
  expect(search().query()).toBeNull()
  expect(tagsButton().query()).toBeNull()
})

test.each([
  [['Person'], 'Base for Person'],
  [['Person', 'Company', 'Club'], 'Base for Person, Company and Club'],
])('EntityList_Base_SaysWhoIsBasedOnIt', async (baseFor, text) => {
  // Arrange
  const contact = entity('Contact', { baseFor, connectsTo: ['Order'] })

  // Act
  await renderList({ respond: () => pageBody([contact]) })

  // Assert
  await expect.element(rows().getByText(text, { exact: true })).toBeVisible()
  await expect.element(rows().getByText('Connects to Order')).toBeVisible()
})

test.each(['light', 'dark'])('EntityList_PhoneFilters%s_FitAndAreEasyToTouch', async (theme) => {
  // Arrange
  await page.viewport(390, 700)
  document.documentElement.classList.toggle('dark', theme === 'dark')

  // Act
  await renderList({ tags, at: '/?tag=sales&baseOnly=true', isViewOnly: true })

  // Assert
  await expect.element(search()).toBeVisible()
  for (const control of [search(), tagsButton(), baseOnly()]) {
    expect(control.element().getBoundingClientRect().height).toBe(44)
  }
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(390)
  document.documentElement.classList.remove('dark')
})
