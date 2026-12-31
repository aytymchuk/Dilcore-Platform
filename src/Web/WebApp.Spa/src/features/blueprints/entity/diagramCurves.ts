import type { Line, Parts, Point } from './diagramLayout'

// The curved lines of a diagram: several to one neighbor, and those of the entity to itself.

// A box of a row that the lines curve to, with the words on each of them.
export type Curved = {
  kind: 'base' | 'neighbor'
  id: string
  name: string
  labels: string[]
}

export type Row = {
  items: Curved[]
  // The middle of the diagram, and of the entity.
  center: number
  // The middle of the row, and the edge of the entity that the lines leave.
  y: number
  from: number
  // From one line to the next, where the words stand.
  pitch: number
}

export const boxHeight = 44
export const boxWidth = 132
const wideBoxWidth = 148

// The middles of `count` things side by side, around `center`.
export function spread(center: number, count: number, step: number) {
  return Array.from({ length: count }, (_, index) => center + (index - (count - 1) / 2) * step)
}

// Where lines leave or reach a box: apart, and within its width.
function ends(center: number, count: number) {
  return spread(center, count, Math.min(80, 100 / Math.max(1, count - 1)))
}

// All lines of a row have the same heights and keep their order from end to end, so none cross.
function curve([from, to]: Point, x: number, [end, edge]: Point): Point[] {
  const middle = (to + edge) / 2
  const leaving = (to + middle) / 2
  const reaching = (middle + edge) / 2

  return [
    [from, to],
    [from, leaving],
    [x, leaving],
    [x, middle],
    [x, reaching],
    [end, reaching],
    [end, edge],
  ]
}

function placeItem(parts: Parts, row: Row, item: Curved, exits: number[], xs: number[]) {
  const { kind, id, name } = item
  const x = xs.reduce((sum, one) => sum + one, 0) / xs.length
  const width = item.labels.length > 1 ? wideBoxWidth : boxWidth
  const edge = row.y - (Math.sign(row.y) * boxHeight) / 2
  const reached = ends(x, item.labels.length)

  parts.boxes.push({ id, name, kind, x, y: row.y, width, height: boxHeight })
  item.labels.forEach((text, index) => {
    const points = curve([exits[index], row.from], xs[index], [reached[index], edge])
    parts.lines.push({ isDashed: kind === 'base', isCurved: true, points })
    parts.labels.push({ text, x: xs[index], y: (row.from + edge) / 2, width: row.pitch - 24 })
  })
}

// One column for each line, and each box in the middle of its own.
export function placeColumns(parts: Parts, row: Row) {
  const count = row.items.reduce((sum, item) => sum + item.labels.length, 0)
  const xs = spread(row.center, count, row.pitch)
  const exits = ends(row.center, count)
  let at = 0

  row.items.forEach((item) => {
    const next = at + item.labels.length
    placeItem(parts, row, item, exits.slice(at, next), xs.slice(at, next))
    at = next
  })
}

const loopPitch = 28
const loopReach = 36
// Where the words of a loop start, past its furthest point.
export const loopWords = 34

// The middle and width of the box that the loops are on, and the most room for their words.
type Looped = { center: number; box: number; width: number }

export function loopedHeight(count: number) {
  return Math.max(boxHeight, Math.ceil(count / 2) * loopPitch + 16)
}

function loop(edge: number, side: number, y: number): Line {
  const reach = edge + side * loopReach

  return {
    isDashed: false,
    isCurved: true,
    points: [
      [edge, y - 7],
      [reach, y - 13],
      [reach, y + 13],
      [edge, y + 7],
    ],
  }
}

// Loops leave the box and return to it, on the right and the left in turn.
export function placeLoops(parts: Parts, names: string[], { center, box, width }: Looped) {
  names.forEach((text, index) => {
    const isRight = index % 2 === 0
    const side = isRight ? 1 : -1
    const onSide = isRight ? Math.ceil(names.length / 2) : Math.floor(names.length / 2)
    const y = (Math.floor(index / 2) - (onSide - 1) / 2) * loopPitch
    const edge = center + (side * box) / 2

    parts.lines.push(loop(edge, side, y))
    const x = edge + side * loopWords
    parts.labels.push({ text, x, y, width, align: isRight ? 'start' : 'end' })
  })
}
