import { expect, test } from 'vitest'

import type { DiagramModel } from './diagram'
import { type Box, type Label, layoutOf, type Line, type Point } from './diagramLayout'

const named = (id: string) => ({ id, name: id })
const many = (count: number, prefix: string) =>
  Array.from({ length: count }, (_, index) => named(`${prefix}${index}`))

// `lines` says how many lines each neighbor has: a number of neighbors has one each.
function model(neighbors: number | number[], derived = 0, hasBase = false, self = 0): DiagramModel {
  const lines = typeof neighbors === 'number' ? Array<number>(neighbors).fill(1) : neighbors

  return {
    current: named('current'),
    base: hasBase ? named('base') : undefined,
    derived: many(derived, 'd'),
    self: Array.from({ length: self }, (_, index) => `self ${index}`),
    neighbors: lines.map((count, at) => ({
      ...named(`n${at}`),
      labels: Array.from({ length: count }, (_, index) => `line ${at}.${index}`),
    })),
  }
}

function overlap(a: Box, b: Box) {
  return (
    Math.abs(a.x - b.x) < (a.width + b.width) / 2 && Math.abs(a.y - b.y) < (a.height + b.height) / 2
  )
}

function find(boxes: Box[], id: string) {
  return boxes.find((box) => box.id === id) as Box
}

test('layoutOf_ThreeNeighbors_PutsOneAboveAndTwoBelow', () => {
  // Act
  const { boxes, width } = layoutOf(model(3), 'small')

  // Assert
  const current = find(boxes, 'current')
  expect(width).toBe(440)
  expect(find(boxes, 'n0').x).toBe(current.x)
  expect(find(boxes, 'n0').y).toBeLessThan(current.y)
  expect(find(boxes, 'n1').y).toBeGreaterThan(current.y)
  expect(find(boxes, 'n2').y).toBe(find(boxes, 'n1').y)
})

test('layoutOf_BaseAndNeighbor_PutsBothAboveWithADashedBasedOn', () => {
  // Act
  const { boxes, lines, labels } = layoutOf(model(2, 0, true), 'small')

  // Assert
  expect(find(boxes, 'base').y).toBe(find(boxes, 'n0').y)
  expect(find(boxes, 'base').x).toBeLessThan(find(boxes, 'n0').x)
  expect(lines.filter((line) => line.isDashed)).toHaveLength(1)
  expect(labels.map(({ text }) => text)).toContain('based on')
})

test.each([
  ['small', 0],
  ['small', 9],
  ['full', 0],
  ['full', 9],
] as const)('layoutOf_%sWithDerived%i_OverlapsNothingAndStaysInside', (variant, count) => {
  // Act
  const { boxes, labels, width, height } = layoutOf(model(9, count, true), variant)

  // Assert
  boxes.forEach((box, index) => {
    expect(box.x - box.width / 2).toBeGreaterThanOrEqual(0)
    expect(box.x + box.width / 2).toBeLessThanOrEqual(width)
    expect(box.y - 22).toBeGreaterThanOrEqual(0)
    expect(box.y + 22).toBeLessThanOrEqual(height)
    expect(boxes.slice(index + 1).filter((other) => overlap(box, other))).toEqual([])
  })
  expect(labels.every(({ y }) => y > 0 && y < height)).toBe(true)
})

test('layoutOf_Derived_PutsThemBelowOnDashedLinesWithOneLabel', () => {
  // Act
  const { boxes, lines, labels } = layoutOf(model(1, 9), 'small')

  // Assert
  const current = find(boxes, 'current')
  const below = boxes.filter((box) => box.id.startsWith('d'))
  expect(below).toHaveLength(9)
  expect(below.every((box) => box.y > current.y)).toBe(true)
  expect(find(boxes, 'n0').y).toBeLessThan(current.y)
  expect(lines.filter((line) => line.isDashed)).toHaveLength(9)
  expect(labels.filter(({ text }) => text === 'base for')).toHaveLength(1)
})

test.each([1, 2, 7])('layoutOf_FullWith%iDerived_KeepsThemCentredOrInRows', (count) => {
  // Act
  const { boxes, width } = layoutOf(model(0, count), 'full')

  // Assert
  const firstRow = boxes.filter((box) => box.y === find(boxes, 'd0').y)
  expect(width).toBe(980)
  expect(firstRow).toHaveLength(Math.min(count, 6))
  expect(firstRow.reduce((sum, box) => sum + box.x, 0) / firstRow.length).toBe(width / 2)
})

test.each([
  ['small', 9],
  ['small', 40],
  ['full', 40],
] as const)('layoutOf_%sWith%iNeighbors_PlacesEveryOne', (variant, count) => {
  // Act
  const { boxes, height } = layoutOf(model(count, 2, true), variant)

  // Assert
  const neighbors = boxes.filter((box) => box.id.startsWith('n'))
  expect(neighbors).toHaveLength(count)
  expect(neighbors.every((box) => box.y > 0 && box.y < height)).toBe(true)
})

type Rect = { left: number; right: number; top: number; bottom: number }

// Words are 22px high and at most as wide as their width allows.
function rectOf({ x, y, width, align }: Label): Rect {
  const left = { start: x, end: x - width, middle: x - width / 2 }[align ?? 'middle']

  return { left, right: left + width, top: y - 11, bottom: y + 11 }
}

function boxRect({ x, y, width, height }: Box): Rect {
  return { left: x - width / 2, right: x + width / 2, top: y - height / 2, bottom: y + height / 2 }
}

function meets(a: Rect, b: Rect) {
  return a.left < b.right && b.left < a.right && a.top < b.bottom && b.top < a.bottom
}

function between([ax, ay]: Point, [bx, by]: Point, t: number): Point {
  return [ax + (bx - ax) * t, ay + (by - ay) * t]
}

function bezier(points: Point[], t: number): Point {
  return points.length === 1
    ? points[0]
    : bezier(
        points.slice(1).map((point, index) => between(points[index], point, t)),
        t,
      )
}

// Points close together along a line, straight or curved.
function trace({ points, isCurved }: Line): Point[] {
  const size = isCurved ? 3 : 1
  const count = (points.length - 1) / size

  return Array.from({ length: count }, (_, index) =>
    points.slice(index * size, index * size + size + 1),
  ).flatMap((part) => Array.from({ length: 101 }, (_, step) => bezier(part, step / 100)))
}

function crosses(line: Line, rect: Rect) {
  return trace(line).some(
    ([x, y]) => x > rect.left && x < rect.right && y > rect.top && y < rect.bottom,
  )
}

test.each([
  ['two with one neighbor', model([2, 1])],
  ['three with one neighbor', model([3, 1])],
  ['six with one neighbor', model([6])],
  ['two neighbors with several', model([2, 3, 1, 1])],
  ['several with a base', model([3], 0, true)],
  ['several with a base and derived', model([2, 1, 3], 3, true)],
  ['one to itself', model([1], 0, false, 1)],
  ['two to itself', model([2, 1], 0, false, 2)],
  ['five to itself with everything', model([2, 1], 3, true, 5)],
])('layoutOf_%s_KeepsWordsAndLinesApart', (_, shown) => {
  for (const variant of ['small', 'full'] as const) {
    // Act
    const { boxes, labels, lines, width, height } = layoutOf(shown, variant)

    // Assert
    labels.map(rectOf).forEach((rect, index, all) => {
      expect(rect.left).toBeGreaterThanOrEqual(0)
      expect(rect.right).toBeLessThanOrEqual(width)
      expect(all.slice(index + 1).filter((other) => meets(rect, other))).toEqual([])
      expect(boxes.filter((box) => meets(rect, boxRect(box)))).toEqual([])
      // "base for" stands on the line that all those based on it share.
      const isShared = labels[index].text === 'base for'
      expect(lines.filter((line) => crosses(line, rect)).length).toBeLessThanOrEqual(
        isShared ? lines.length : 1,
      )
    })
    boxes.forEach((box, index) => {
      expect(box.x - box.width / 2).toBeGreaterThanOrEqual(0)
      expect(box.x + box.width / 2).toBeLessThanOrEqual(width)
      expect(box.y - box.height / 2).toBeGreaterThanOrEqual(0)
      expect(box.y + box.height / 2).toBeLessThanOrEqual(height)
      expect(boxes.slice(index + 1).filter((other) => overlap(box, other))).toEqual([])
    })
  }
})

test('layoutOf_TwoWithOneNeighbor_CurvesOneOnEachSideAsInTheMockup', () => {
  // Act
  const { boxes, lines, labels, width } = layoutOf(model([2, 1]), 'small')

  // Assert
  expect(width).toBe(440)
  expect(find(boxes, 'n0').x).toBe(220)
  expect(find(boxes, 'n0').y).toBeLessThan(find(boxes, 'current').y)
  expect(find(boxes, 'n1').y).toBeGreaterThan(find(boxes, 'current').y)
  const two = labels.filter(({ text }) => text.startsWith('line 0.'))
  expect(two.map(({ x }) => x)).toEqual([108, 332])
  expect(two[0].y).toBe(two[1].y)
  expect(lines.filter((line) => line.isCurved)).toHaveLength(2)
})

test('layoutOf_ManyLines_WidensTheDiagram', () => {
  // Act
  const { width, lines } = layoutOf(model([6]), 'small')

  // Assert
  expect(width).toBeGreaterThan(440)
  expect(lines).toHaveLength(6)
})

test('layoutOf_SeveralWithoutDerived_PutsTheOtherNeighborsOnTheOtherSide', () => {
  // Act
  const { boxes } = layoutOf(model([1, 2, 1, 3]), 'small')

  // Assert
  const current = find(boxes, 'current')
  expect(['n1', 'n3'].every((id) => find(boxes, id).y > current.y)).toBe(true)
  expect(['n0', 'n2'].every((id) => find(boxes, id).y < current.y)).toBe(true)
})

test('layoutOf_ToItself_LeavesTheBoxAndReturnsOnTheRightThenTheLeft', () => {
  // Act
  const { boxes, lines, labels } = layoutOf(model(0, 0, false, 2), 'small')

  // Assert
  const current = find(boxes, 'current')
  const edges = lines.map(({ points }) => [points[0][0], points.at(-1)?.[0]])
  expect(edges).toEqual([
    [current.x + 66, current.x + 66],
    [current.x - 66, current.x - 66],
  ])
  expect(labels.map(({ text, align }) => [text, align])).toEqual([
    ['self 0', 'start'],
    ['self 1', 'end'],
  ])
})
