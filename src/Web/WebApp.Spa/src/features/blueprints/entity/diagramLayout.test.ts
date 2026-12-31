import { expect, test } from 'vitest'

import type { DiagramModel } from './diagram'
import { type Box, layoutOf } from './diagramLayout'

const named = (id: string) => ({ id, name: id })
const many = (count: number, prefix: string) =>
  Array.from({ length: count }, (_, index) => named(`${prefix}${index}`))

function model(neighbors: number, derived = 0, hasBase = false): DiagramModel {
  return {
    current: named('current'),
    base: hasBase ? named('base') : undefined,
    derived: many(derived, 'd'),
    neighbors: many(neighbors, 'n').map((one) => ({ ...one, label: 'has one x' })),
  }
}

function overlap(a: Box, b: Box) {
  return Math.abs(a.x - b.x) < (a.width + b.width) / 2 && Math.abs(a.y - b.y) < 44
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

test('layoutOf_Note_MakesTheCurrentBoxTaller', () => {
  // Act
  const { boxes, lines } = layoutOf({ ...model(0), note: 'has one other x' }, 'small')

  // Assert
  expect(boxes).toEqual([
    expect.objectContaining({ kind: 'current', note: 'has one other x', height: 64 }),
  ])
  expect(lines).toEqual([])
})
