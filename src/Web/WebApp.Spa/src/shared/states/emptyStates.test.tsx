import { expect, test, vi } from 'vitest'

import { renderWithServices } from '@/shared/testing/services'

import { EmptySection } from './EmptySection'
import { FirstStep } from './FirstStep'
import { NoMatch } from './NoMatch'

const title = 'No entities yet'
const description = 'When an owner creates one, you will see it here.'

test('FirstStep_WithAStep_ShowsItUnderTheTitleWithoutAPicture', async () => {
  // Act
  const screen = await renderWithServices(
    <FirstStep title="Create your first one" description="It is for orders.">
      <button>Create one</button>
    </FirstStep>,
  )

  // Assert
  await expect
    .element(screen.getByRole('heading', { level: 1, name: 'Create your first one' }))
    .toBeVisible()
  await expect.element(screen.getByText('It is for orders.')).toBeVisible()
  await expect.element(screen.getByRole('button', { name: 'Create one' })).toBeVisible()
  expect(screen.container.querySelector('svg')).toBeNull()
})

test('FirstStep_PersonWhoMayNotCreate_ExplainsWhoCanWithAPictureAndNoButton', async () => {
  // Arrange
  const mayCreate = false

  // Act
  const screen = await renderWithServices(
    <FirstStep title={title} description={description}>
      {mayCreate && <button>Create one</button>}
    </FirstStep>,
  )

  // Assert
  await expect.element(screen.getByRole('heading', { name: title })).toBeVisible()
  await expect.element(screen.getByText(description)).toBeVisible()
  expect(screen.getByRole('button').query()).toBeNull()
  expect(screen.container.querySelector('svg')?.getAttribute('aria-hidden')).toBe('true')
})

test('NoMatch_SearchWithoutAResult_NamesItAndOffersOnlyToClear', async () => {
  // Arrange
  const onClear = vi.fn()
  const screen = await renderWithServices(<NoMatch term="invoice" onClear={onClear} />)
  const message = screen.getByRole('status')
  await expect
    .element(message.getByRole('heading', { name: 'Nothing matches “invoice”' }))
    .toBeVisible()
  expect(screen.getByRole('button').elements()).toHaveLength(1)

  // Act
  await screen.getByRole('button', { name: 'Clear search' }).click()

  // Assert
  expect(onClear).toHaveBeenCalledOnce()
})

test('EmptySection_WithAnAction_ShowsOneLineAndOneButtonWithoutAPicture', async () => {
  // Arrange
  const onClick = vi.fn()
  const screen = await renderWithServices(
    <EmptySection text="Connect Order to other entities." action={{ label: 'Add', onClick }} />,
  )
  await expect.element(screen.getByText('Connect Order to other entities.')).toBeVisible()

  // Act
  await screen.getByRole('button', { name: 'Add' }).click()

  // Assert
  expect(onClick).toHaveBeenCalledOnce()
  expect(screen.container.querySelector('p svg, svg[viewBox="0 0 160 120"]')).toBeNull()
})

test('EmptySection_PersonWhoMayNotAdd_ShowsTheLineAlone', async () => {
  // Act
  const screen = await renderWithServices(<EmptySection text="No relationships yet." />)

  // Assert
  await expect.element(screen.getByText('No relationships yet.')).toBeVisible()
  expect(screen.getByRole('button').query()).toBeNull()
})

test.each([
  [undefined, 'Nothing matches these filters'],
  ['invoice', 'Nothing matches “invoice”'],
])('NoMatch_FiltersWithTerm%s_OffersToClearEverything', async (term, title) => {
  // Act
  const screen = await renderWithServices(<NoMatch term={term} hasFilters onClear={vi.fn()} />)

  // Assert
  await expect.element(screen.getByRole('heading', { name: title })).toBeVisible()
  await expect
    .element(screen.getByText('Remove a filter or search for another word.'))
    .toBeVisible()
  await expect.element(screen.getByRole('button', { name: 'Clear all' })).toBeVisible()
})
