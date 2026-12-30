import type { DiagramModel, Named, Neighbor } from './diagram'

// Where the boxes, lines and words of a diagram go. The rules are fixed: the base and related
// entities stand in rows above and below the entity, and those based on it in rows below.

export type Variant = 'small' | 'full'

export type Box = Named & {
  kind: 'current' | 'base' | 'derived' | 'neighbor'
  // The middle of the box.
  x: number
  y: number
  width: number
  height: number
  note?: string
}

export type Point = [x: number, y: number]

export type Line = { points: Point[]; isDashed: boolean }

export type Label = { text: string; x: number; y: number; width: number }

export type Layout = {
  width: number
  height: number
  boxes: Box[]
  lines: Line[]
  labels: Label[]
}

type Sizes = {
  width: number
  boxWidth: number
  perRow: number
  step: number
  labelWidth: number
  derivedPerRow: number
  derivedStep: number
  // From the middle of the entity to the first row below it, and from row to row.
  derivedFirst: number
  derivedPitch: number
  // The label "base for" is this far below the middle of the entity.
  derivedLabel: number
  // A line over each row, where the rows are too wide to be reached from their sides.
  hasBus: boolean
}

const sizes: Record<Variant, Sizes> = {
  small: {
    width: 440,
    boxWidth: 132,
    perRow: 2,
    step: 220,
    labelWidth: 210,
    derivedPerRow: 2,
    derivedStep: 220,
    derivedFirst: 120,
    derivedPitch: 60,
    derivedLabel: 65,
    hasBus: false,
  },
  full: {
    width: 980,
    boxWidth: 148,
    perRow: 4,
    step: 240,
    labelWidth: 230,
    derivedPerRow: 6,
    derivedStep: 160,
    derivedFirst: 200,
    derivedPitch: 100,
    derivedLabel: 100,
    hasBus: true,
  },
}

const boxHeight = 44
const notedHeight = 64
const margin = 16
const rowStart = 140
const rowPitch = 120
// From the middle of a row to where the lines to the next one turn aside.
const turn = 32

type Item = (Neighbor | (Named & { label: string })) & { kind: 'base' | 'neighbor' }

type Parts = Pick<Layout, 'boxes' | 'lines' | 'labels'>

function empty(): Parts {
  return { boxes: [], lines: [], labels: [] }
}

function chunk<T>(items: T[], size: number) {
  return Array.from({ length: Math.ceil(items.length / size) }, (_, row) =>
    items.slice(row * size, (row + 1) * size),
  )
}

// The middles of `count` boxes side by side, around the middle of the diagram.
function columns({ width }: Sizes, count: number, step: number) {
  return Array.from({ length: count }, (_, index) => width / 2 + (index - (count - 1) / 2) * step)
}

// The base or a related entity, with its line from the entity and the words on that line.
function place(parts: Parts, size: Sizes, item: Item, x: number, row: number, direction: number) {
  const { kind, label, id, name } = item
  const center = size.width / 2
  const y = direction * (rowStart + rowPitch * row)
  const previous = rowStart + rowPitch * (row - 1) + turn
  const junction = row === 0 ? 0 : direction * previous
  const nearEdge = direction * (rowStart + rowPitch * row - boxHeight / 2)
  const labelY = row === 0 ? (direction * rowStart) / 2 : (junction + nearEdge) / 2

  parts.boxes.push({ id, name, kind, x, y, width: size.boxWidth, height: boxHeight })
  parts.labels.push({ text: label, x, y: labelY, width: size.labelWidth })
  parts.lines.push({
    isDashed: kind === 'base',
    points: [
      [center, 0],
      [center, junction],
      [x, junction],
      [x, y],
    ],
  })
}

// Full rows stand nearest, so that a row with a box in the middle has no line to pass through it.
function placeRows(parts: Parts, size: Sizes, items: Item[], direction: number) {
  chunk(items, size.perRow).forEach((rowItems, row) => {
    const xs = columns(size, rowItems.length, size.step)
    rowItems.forEach((item, index) => place(parts, size, item, xs[index], row, direction))
  })
}

function derivedLine(size: Sizes, x: number, y: number, row: number): Point[] {
  const center = size.width / 2
  // The first row's line is the one that the words stand on.
  const bus = row === 0 ? y - size.derivedLabel : y - 48
  const corner = size.hasBus ? bus : y

  return [
    [center, 0],
    [center, corner],
    [x, corner],
    [x, y],
  ]
}

function placeDerived(parts: Parts, size: Sizes, derived: Named[]) {
  const count = Math.min(derived.length, size.derivedPerRow)
  const xs = columns(size, count, size.derivedStep)

  derived.forEach(({ id, name }, index) => {
    const row = Math.floor(index / size.derivedPerRow)
    const x = xs[index % size.derivedPerRow]
    const y = size.derivedFirst + size.derivedPitch * row

    parts.boxes.push({ id, name, kind: 'derived', x, y, width: size.boxWidth, height: boxHeight })
    parts.lines.push({ isDashed: true, points: derivedLine(size, x, y, row) })
  })
  if (derived.length > 0) {
    const text = 'base for'
    parts.labels.push({ text, x: size.width / 2, y: size.derivedLabel, width: size.labelWidth })
  }
}

// Half above and half below, or all above when the entities based on this one are below.
function aboveCount({ derived }: DiagramModel, count: number) {
  return derived.length > 0 ? count : Math.min(count, Math.max(1, Math.floor(count / 2)))
}

function placeAround(parts: Parts, size: Sizes, model: DiagramModel) {
  const neighbors: Item[] = model.neighbors.map((neighbor) => ({ ...neighbor, kind: 'neighbor' }))
  const base: Item[] = model.base ? [{ ...model.base, kind: 'base', label: 'based on' }] : []
  const above = aboveCount(model, neighbors.length)

  placeRows(parts, size, [...base, ...neighbors.slice(0, above)], -1)
  placeRows(parts, size, neighbors.slice(above), 1)
}

// Moves everything down, so that the highest box stands below the top edge.
function framed({ boxes, lines, labels }: Parts) {
  const top = Math.min(...boxes.map((box) => box.y - box.height / 2)) - margin
  const bottom = Math.max(...boxes.map((box) => box.y + box.height / 2)) + margin

  return {
    height: bottom - top,
    boxes: boxes.map((box) => ({ ...box, y: box.y - top })),
    labels: labels.map((label) => ({ ...label, y: label.y - top })),
    lines: lines.map((line) => ({
      ...line,
      points: line.points.map(([x, y]): Point => [x, y - top]),
    })),
  }
}

export function layoutOf(model: DiagramModel, variant: Variant): Layout {
  const size = sizes[variant]
  const parts = empty()
  const { current, note } = model

  parts.boxes.push({
    ...current,
    kind: 'current',
    note,
    x: size.width / 2,
    y: 0,
    width: size.boxWidth,
    height: note ? notedHeight : boxHeight,
  })
  placeAround(parts, size, model)
  placeDerived(parts, size, model.derived)

  return { width: size.width, ...framed(parts) }
}
