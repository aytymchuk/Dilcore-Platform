import { beforeEach, expect, test } from 'vitest'
import { page, userEvent } from 'vitest/browser'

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

const figure = () => page.getByRole('figure')
const box = (name: string) => figure().getByTitle(name, { exact: true })
const inPopup = (name: string) => dialog().getByRole('button', { name, exact: true })

const to = (index: number) =>
  relationship({
    schemaName: `side${index}`,
    name: `Side ${index}`,
    entityId: `n${index}`,
    entityName: `Neighbor ${index}`,
  })
const several = (count: number) => Array.from({ length: count }, (_, index) => to(index + 1))

const derived = (count: number) =>
  Array.from({ length: count }, (_, index) => ({
    id: `d${index + 1}`,
    name: `Kind ${index + 1}`,
    basedOnId: 'o',
  }))

type More = Partial<ReturnType<typeof sampleEntity>>

// The page of Order, with whatever it is connected to.
function open(more: More = {}, others: Record<string, ReturnType<typeof sampleEntity>> = {}) {
  const o = { ...sampleEntity('o', 'Order'), ...more }

  return openRelationships({ server: { entities: { o, ...others } } })
}

const contact = (relationships: Relationship[] = []) => ({
  basedOn: { id: 'c', name: 'Contact' },
  bases: [{ id: 'c', name: 'Contact', fields: [], relationships }],
})

const customer = () =>
  sampleEntity('c', 'Customer', [
    relationship({ schemaName: 'orders', type: 'OneToMany', entityId: 'o', entityName: 'Order' }),
  ])

beforeEach(async () => {
  await page.viewport(1024, 800)
  document.documentElement.classList.remove('dark')
})

test('DiagramFigure_NothingConnected_ShowsNoDiagram', async () => {
  // Act
  await open()

  // Assert
  await expect.element(heading('Connect Order to other entities')).toBeVisible()
  expect(figure().query()).toBeNull()
})

test('DiagramFigure_OneNeighbor_ShowsBothBelowTheSentences', async () => {
  // Act
  await open({ relationships: [relationship()] })

  // Assert
  await expect.element(text('What Order is connected to. Press a box to look at it.')).toBeVisible()
  await expect.element(box('Order')).toBeVisible()
  await expect.element(box('Customer')).toBeVisible()
  await expect.element(figure().getByText('belongs to one customer')).toBeVisible()
  const list = page.getByRole('list').element().getBoundingClientRect()
  expect(figure().element().getBoundingClientRect().top).toBeGreaterThanOrEqual(list.bottom)
})

test.each([8, 30])('DiagramFigure_%iNeighbors_ShowsEveryOne', async (count) => {
  // Act
  await open({ relationships: several(count) })

  // Assert
  await expect.element(box(`Neighbor ${count}`)).toBeVisible()
  expect(
    figure()
      .getByTitle(/^Neighbor /)
      .elements(),
  ).toHaveLength(count)
})

const words = (text: string) => figure().getByText(text, { exact: true })

const named = (names: string[], more: Partial<Relationship> = {}) =>
  names.map((name) => relationship({ schemaName: name, name, ...more }))

function rectOf(element: Element) {
  return element.getBoundingClientRect()
}

function meet(one: DOMRect, other: DOMRect) {
  const isApartSideways = one.right <= other.left || other.right <= one.left
  const isApartDown = one.bottom <= other.top || other.bottom <= one.top

  return isApartSideways === false && isApartDown === false
}

// No words lie on other words or on a box.
function overlapping(names: string[]) {
  const boxes = [...figure().element().querySelectorAll('a[title], span[title].border')]
  const texts = names.map((name) => words(name).element())

  return texts.flatMap((text, index) =>
    [...texts.slice(index + 1), ...boxes].filter((other) => meet(rectOf(text), rectOf(other))),
  )
}

test.each([[['Billing', 'Delivery']], [['Billing', 'Delivery', 'Buyer']]])(
  'DiagramFigure_SeveralWithOneNeighbor_HasALineForEach %#',
  async (names) => {
    // Act
    await open({ relationships: named(names) })

    // Assert
    await expect.element(words(names[0])).toBeVisible()
    expect(box('Customer').elements()).toHaveLength(1)
    expect(figure().element().querySelectorAll('path[d*="C"]')).toHaveLength(names.length)
    expect(overlapping(names)).toEqual([])
  },
)

test('DiagramFigure_TwoThroughAnEntityBackToItself_ShowsTheEntityInBetween', async () => {
  // Arrange
  const names = ['Buy Order links', 'Sell Order links']
  const between = {
    type: 'OneToMany' as const,
    entityId: 'x',
    entityName: 'Order link',
    leadsTo: { entityId: 'o', entityName: 'Order' },
  }

  // Act
  await open({ relationships: [...named(names, between), relationship()] })

  // Assert
  await expect.element(box('Order link')).toBeVisible()
  await expect.element(words(names[1])).toBeVisible()
  await expect.element(words('belongs to one customer')).toBeVisible()
  expect(box('Order').elements()).toHaveLength(1)
  expect(overlapping([...names, 'belongs to one customer'])).toEqual([])
})

test.each([[['Parent']], [['Parent', 'Manager']]])(
  'DiagramFigure_ToItself_HasALoopForEachAndNoNote %#',
  async (names) => {
    // Act
    await open({ relationships: named(names, { entityId: 'o', entityName: 'Order' }) })

    // Assert
    await expect.element(words(names[0])).toBeVisible()
    expect(box('Order').element().textContent).toBe('Order')
    expect(figure().element().querySelectorAll('path[d*="C"]')).toHaveLength(names.length)
    expect(overlapping(names)).toEqual([])
  },
)

test('DiagramFigure_Base_ShowsItAboveWithItsNeighbors', async () => {
  // Act
  await open(contact([relationship()]))

  // Assert
  await expect.element(figure().getByText('based on')).toBeVisible()
  await expect.element(box('Contact')).toBeVisible()
  await expect.element(box('Customer')).toBeVisible()
  const top = (name: string) => box(name).element().getBoundingClientRect().top
  expect(top('Contact')).toBeLessThan(top('Order'))
})

test('DiagramFigure_BaseWithoutRelationships_StillShowsTheDiagram', async () => {
  // Act
  await open(contact())

  // Assert
  await expect.element(box('Contact')).toBeVisible()
  await expect.element(button('Add relationship')).toBeVisible()
  expect(page.getByRole('list').query()).toBeNull()
})

test.each([2, 9])('DiagramFigure_%iBasedOnIt_ShowsEveryOneWithASentence', async (count) => {
  // Arrange
  const further = { id: 'x', name: 'Further', basedOnId: 'd1' }

  // Act
  await open({ derived: [...derived(count), further] })

  // Assert
  await expect.element(figure().getByText('base for', { exact: true })).toBeVisible()
  expect(
    figure()
      .getByTitle(/^Kind /)
      .elements(),
  ).toHaveLength(count)
  expect(box('Further').query()).toBeNull()
  expect(page.getByRole('listitem').elements()).toHaveLength(count)
  await expect.element(page.getByRole('listitem').first()).toMatchTextContent('Base for Kind 1')
})

test('DiagramFigure_DerivedNotRead_SaysSo', async () => {
  // Act
  await open({ relationships: [relationship()], derivedIncomplete: true })

  // Assert
  await expect.element(text('Some entities based on this one could not be loaded.')).toBeVisible()
})

test('DiagramFigure_ForScreenReaders_IsSkipped', async () => {
  // Act
  await open({ relationships: [relationship()] })

  // Assert
  await expect.element(box('Customer')).toBeVisible()
  const link = box('Customer').element()
  expect(link.closest('[aria-hidden="true"]')).not.toBeNull()
  expect(link.getAttribute('tabindex')).toBe('-1')
  expect(figure().getByRole('link').query()).toBeNull()
})

test('DiagramFigure_NeighborPressed_OpensItAndBackReturns', async () => {
  // Arrange
  const { router } = await open({ relationships: [relationship()] }, { c: customer() })

  // Act
  await box('Customer').click()

  // Assert
  await expect.element(heading('Customer')).toBeVisible()
  expect(router.state.location.pathname).toBe('/entities/c/relationships')
  await router.navigate(-1)
  await expect.element(heading('Order')).toBeVisible()
})

test('DiagramFigure_OnAPhone_ShowsOnlyTheSentences', async () => {
  // Arrange
  await page.viewport(700, 800)

  // Act
  await open({ relationships: [relationship()] })

  // Assert
  await expect.element(heading('Relationships')).toBeVisible()
  expect(figure().query()).toBeNull()
  expect(button('Full screen').query()).toBeNull()
})

test.each(['close button', 'Escape'])(
  'DiagramPopup_ClosedWith%s_ReturnsFocusToTheButton',
  async (way) => {
    // Arrange
    await open({ relationships: [relationship()] })
    await button('Full screen').click()
    await expect.element(heading('What Order is connected to')).toBeVisible()
    expect(dialog().element().contains(document.activeElement)).toBe(true)

    // Act
    await (way === 'Escape' ? userEvent.keyboard('{Escape}') : button('Close').click())

    // Assert
    await expect.poll(() => dialog().query()).toBeNull()
    await expect.element(button('Full screen')).toHaveFocus()
  },
)

test('DiagramPopup_ManyNeighbors_ShowsAllOverTheWholeScreenAndScrolls', async () => {
  // Arrange
  await page.viewport(800, 500)
  await open({ relationships: several(12) })

  // Act
  await button('Full screen').click()

  // Assert
  await expect.element(inPopup('Neighbor 12')).toBeInTheDocument()
  expect(
    dialog()
      .getByRole('button', { name: /^Neighbor / })
      .elements(),
  ).toHaveLength(12)
  await expect.poll(() => dialog().element().getBoundingClientRect().width).toBe(800 - 32)
  const scroller = dialog().element().querySelector('[data-scroller]') as HTMLElement
  expect(scroller.scrollWidth).toBeGreaterThan(scroller.clientWidth)
})

test('DiagramPopup_BoxPressed_ShowsThatEntityAndKeepsThePage', async () => {
  // Arrange
  const { router } = await open({ relationships: [relationship()] }, { c: customer() })
  await button('Full screen').click()

  // Act
  await inPopup('Customer').click()

  // Assert
  await expect.element(heading('What Customer is connected to')).toBeVisible()
  await expect.element(inPopup('Order')).toBeVisible()
  await expect.element(dialog().getByText('Each customer can have many orders')).toBeInTheDocument()
  expect(dialog().element().contains(document.activeElement)).toBe(true)
  expect(router.state.location.pathname).toBe('/entities/o/relationships')
})

test('DiagramPopup_EntityGone_SaysSo', async () => {
  // Arrange
  await open({ relationships: [relationship()] })
  await button('Full screen').click()

  // Act
  await inPopup('Customer').click()

  // Assert
  await expect.element(dialog().getByText('The entity could not be loaded')).toBeVisible()
})

test.each([
  [{ basesIncomplete: true }, 'Some fields and relationships from a base are missing.'],
  [{ derivedIncomplete: true }, 'Some entities based on this one could not be loaded.'],
])('DiagramPopup_EntityNotWhole_SaysWhatIsMissing %#', async (missing, note) => {
  // Arrange
  await open({ relationships: [relationship()] }, { c: { ...customer(), ...missing } })
  await button('Full screen').click()

  // Act
  await inPopup('Customer').click()

  // Assert
  await expect.element(dialog().getByText(note)).toBeVisible()
})

test.each(['light', 'dark'])('DiagramFigure_LongNames%s_AreCutWithTheFullName', async (theme) => {
  // Arrange
  await page.viewport(768, 800)
  document.documentElement.classList.toggle('dark', theme === 'dark')
  const long = 'z'.repeat(128)

  // Act
  await open({ relationships: [relationship({ entityName: long, name: 'y'.repeat(128) })] })

  // Assert
  await expect.element(box(long)).toBeVisible()
  expect(box(long).element().getBoundingClientRect().width).toBe(132)
  expect(document.documentElement.scrollWidth).toBeLessThanOrEqual(768)
})

test('DiagramPopup_SeveralAndToItself_DrawsTheSameLines', async () => {
  // Arrange
  const self = relationship({ schemaName: 'parent', name: 'Parent', entityId: 'o' })
  await open({
    relationships: [...named(['Billing', 'Delivery']), { ...self, entityName: 'Order' }],
  })

  // Act
  await button('Full screen').click()

  // Assert
  await expect.element(dialog().getByText('Delivery', { exact: true })).toBeVisible()
  await expect.element(dialog().getByText('Parent', { exact: true })).toBeVisible()
  expect(dialog().element().querySelectorAll('path[d*="C"]')).toHaveLength(3)
})

test('DiagramFigure_LongLineNames_AreCutWithTheFullName', async () => {
  // Arrange
  const names = ['a'.repeat(128), 'b'.repeat(128)]

  // Act
  await open({ relationships: named(names) })

  // Assert
  const line = figure().getByTitle(names[0], { exact: true })
  await expect.element(line).toBeVisible()
  expect(line.element().scrollWidth).toBeGreaterThan(line.element().clientWidth)
})

test.each(['light', 'dark'])('DiagramFigure_CurrentBox%s_HidesTheLinesBehindIt', async (theme) => {
  // Arrange
  document.documentElement.classList.toggle('dark', theme === 'dark')

  // Act
  await open({ relationships: [relationship()] })

  // Assert: a colour that is not opaque is written with a slash or as rgba.
  await expect.element(box('Order')).toBeVisible()
  expect(getComputedStyle(box('Order').element()).backgroundColor).not.toMatch(/\/|rgba/)
})
