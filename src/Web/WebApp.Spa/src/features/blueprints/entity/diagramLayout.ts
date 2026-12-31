import type { DiagramModel, Named } from './diagram'
import {
  boxHeight,
  boxWidth,
  type Curved,
  loopedHeight,
  loopWords,
  placeColumns,
  placeLoops,
  spread,
} from './diagramCurves'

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
}

export type Point = [x: number, y: number]

// A curved line is a start, then three points for each of its parts, as in a Bézier curve.
export type Line = { points: Point[]; isDashed: boolean; isCurved?: boolean }

// The words are centred on their point, unless they start or end there.
export type Label = { text: string; x: number; y: number; width: number; align?: 'start' | 'end' }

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
  // From line to line where a neighbor has several, and the most room for the words of a loop.
  pitch: number
  loopLabelWidth: number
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
    boxWidth,
    perRow: 2,
    pitch: 168,
    loopLabelWidth: 150,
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
    pitch: 224,
    loopLabelWidth: 200,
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

const margin = 16
const rowStart = 140
const rowPitch = 120
// From the middle of a row to where the lines to the next one turn aside.
const turn = 32
// Two lines to one neighbor stand as far apart as in the mockups, in both diagrams.
const pairPitch = 224
// From the middle of the entity to the row of the neighbors with several lines.
const curvedStart = 200

export type Parts = Pick<Layout, 'boxes' | 'lines' | 'labels'>

// How far loops push the rows out, and whether there are any to keep clear of.
type Loops = { extra: number; isLooped: boolean }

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
  return spread(width / 2, count, step)
}

type Spot = { x: number; row: number; direction: number }

// Where the line turns aside and where its words stand. With loops at the sides of the entity, a line
// leaves from its top or bottom.
function heights({ row, direction }: Spot, { extra, isLooped }: Loops) {
  const start = rowStart + extra
  const isNearest = row === 0
  const first = isLooped ? boxHeight / 2 + extra + 16 : 0
  const junction = isNearest ? first : start + rowPitch * (row - 1) + turn
  const nearEdge = start + rowPitch * row - boxHeight / 2
  const isFromSide = isNearest && isLooped === false
  const labelY = isFromSide ? start / 2 : (junction + nearEdge) / 2

  return {
    y: direction * (start + rowPitch * row),
    junction: direction * junction,
    labelY: direction * labelY,
  }
}

// The base or a related entity, with its line from the entity and the words on that line.
function place(parts: Parts, size: Sizes, item: Curved, spot: Spot, loops: Loops) {
  const { kind, labels, id, name } = item
  const { x } = spot
  const center = size.width / 2
  const { y, junction, labelY } = heights(spot, loops)

  parts.boxes.push({ id, name, kind, x, y, width: size.boxWidth, height: boxHeight })
  parts.labels.push({ text: labels[0], x, y: labelY, width: size.labelWidth })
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
function placeRows(parts: Parts, size: Sizes, items: Curved[], direction: number, loops: Loops) {
  chunk(items, size.perRow).forEach((rowItems, row) => {
    const xs = columns(size, rowItems.length, size.step)
    rowItems.forEach((item, index) =>
      place(parts, size, item, { x: xs[index], row, direction }, loops),
    )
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

function placeDerived(parts: Parts, size: Sizes, derived: Named[], { extra }: Loops) {
  const count = Math.min(derived.length, size.derivedPerRow)
  const xs = columns(size, count, size.derivedStep)

  derived.forEach(({ id, name }, index) => {
    const row = Math.floor(index / size.derivedPerRow)
    const x = xs[index % size.derivedPerRow]
    const y = size.derivedFirst + extra + size.derivedPitch * row

    parts.boxes.push({ id, name, kind: 'derived', x, y, width: size.boxWidth, height: boxHeight })
    parts.lines.push({ isDashed: true, points: derivedLine(size, x, y, row) })
  })
  if (derived.length > 0) {
    const text = 'base for'
    parts.labels.push({
      text,
      x: size.width / 2,
      y: size.derivedLabel + extra,
      width: size.labelWidth,
    })
  }
}

// Half above and half below, or all above when the entities based on this one are below.
function aboveCount({ derived }: DiagramModel, count: number) {
  return derived.length > 0 ? count : Math.min(count, Math.max(1, Math.floor(count / 2)))
}

type Sides = { above: Curved[]; below: Curved[] }

const hasSeveral = (item: Curved) => item.labels.length > 1

// Neighbors with several lines take a side of their own, when nothing is based on the entity.
function sidesOf(model: DiagramModel): Sides {
  const neighbors: Curved[] = model.neighbors.map((one) => ({ ...one, kind: 'neighbor' }))
  const base: Curved[] = model.base ? [{ ...model.base, kind: 'base', labels: ['based on'] }] : []
  const several = neighbors.filter(hasSeveral)
  if (several.length === 0 || model.derived.length > 0) {
    const above = aboveCount(model, neighbors.length)

    return { above: [...base, ...neighbors.slice(0, above)], below: neighbors.slice(above) }
  }

  const single = [...base, ...neighbors.filter((one) => hasSeveral(one) === false)]
  const isSeveralAbove = base.length === 0 && hasSeveral(neighbors[0])

  return isSeveralAbove ? { above: several, below: single } : { above: single, below: several }
}

// A side with a neighbor of several lines is one row, with a column for each line.
function columnsOf(items: Curved[]) {
  return items.some(hasSeveral) ? items.reduce((sum, item) => sum + item.labels.length, 0) : 0
}

function pitchOf(size: Sizes, count: number) {
  return count === 2 ? pairPitch : size.pitch
}

// Wide enough for every column and the words of the loops.
function widthOf(size: Sizes, { above, below }: Sides, loops: number) {
  const rows = [above, below].map((items) => {
    const count = columnsOf(items)
    const pitch = pitchOf(size, count)

    return count ? (count - 1) * pitch + pitch - 24 + margin : 0
  })
  const reach = size.boxWidth / 2 + loopWords + size.loopLabelWidth + margin / 2

  return Math.max(size.width, ...rows, loops ? reach * 2 : 0)
}

function placeSide(parts: Parts, size: Sizes, items: Curved[], direction: number, loops: Loops) {
  const count = columnsOf(items)
  if (count === 0) {
    placeRows(parts, size, items, direction, loops)

    return
  }

  placeColumns(parts, {
    items,
    center: size.width / 2,
    y: direction * (curvedStart + loops.extra),
    from: direction * (boxHeight / 2 + loops.extra),
    pitch: pitchOf(size, count),
  })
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
  const { current, self, derived } = model
  const sides = sidesOf(model)
  const width = widthOf(sizes[variant], sides, self.length)
  const size = { ...sizes[variant], width }
  const height = loopedHeight(self.length)
  const loops = { extra: (height - boxHeight) / 2, isLooped: self.length > 0 }
  const parts = empty()

  const box = size.boxWidth
  parts.boxes.push({ ...current, kind: 'current', x: width / 2, y: 0, width: box, height })
  placeLoops(parts, self, { center: width / 2, box, width: size.loopLabelWidth })
  placeSide(parts, size, sides.above, -1, loops)
  placeSide(parts, size, sides.below, 1, loops)
  placeDerived(parts, size, derived, loops)

  return { width, ...framed(parts) }
}
