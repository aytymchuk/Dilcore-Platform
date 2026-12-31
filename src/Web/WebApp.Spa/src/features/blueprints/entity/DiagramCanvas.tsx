import { cn } from 'cn'
import type { CSSProperties, ReactNode } from 'react'

import type { Box, Label, Layout, Line } from './diagramLayout'

// What makes a box of another entity pressable: a link on the page, a button in the popup.
export type Press = (box: Box, props: PressProps) => ReactNode

export type PressProps = {
  className: string
  style: CSSProperties
  title: string
  children: ReactNode
}

const boxStyle =
  'absolute flex flex-col items-center justify-center rounded-md border px-2 text-foreground'

function styleOf({ x, y, width, height }: Box) {
  return { left: x - width / 2, top: y - height / 2, width, height }
}

function content({ name }: Box) {
  return <span className="w-full truncate text-center">{name}</span>
}

function Boxed({ box, press }: { box: Box; press: Press }) {
  const shared = { style: styleOf(box), title: box.name, children: content(box) }
  if (box.kind === 'current') {
    return (
      <span
        {...shared}
        className={cn(
          boxStyle,
          'border-primary bg-[color-mix(in_srgb,var(--primary)_10%,var(--background))] font-semibold',
        )}
      />
    )
  }

  return press(box, {
    ...shared,
    className: cn(
      boxStyle,
      'bg-background font-medium outline-none hover:bg-accent focus-visible:ring-[3px] focus-visible:ring-ring/50',
    ),
  })
}

// Centred on the point, unless the words start or end there.
const shifts = { start: '', end: '-translate-x-full' }

function Words({ text, x, y, width, align }: Label) {
  return (
    <span
      aria-hidden="true"
      title={text}
      className={cn(
        'absolute -translate-y-1/2 truncate bg-card px-1.5 py-0.5 text-[13px] text-muted-foreground',
        align ? shifts[align] : '-translate-x-1/2',
      )}
      style={{ left: x, top: y, maxWidth: width }}
    >
      {text}
    </span>
  )
}

function pathOf({ points, isCurved }: Line) {
  const [start, ...rest] = points.map((point) => point.join(','))

  return `M${start} ${isCurved ? 'C' : 'L'}${rest.join(' ')}`
}

function Lines({ width, height, lines }: Layout) {
  return (
    <svg
      aria-hidden="true"
      width={width}
      height={height}
      className="absolute inset-0 text-muted-foreground"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.5"
    >
      {lines.map((line, index) => (
        <path key={index} d={pathOf(line)} strokeDasharray={line.isDashed ? '6 4' : undefined} />
      ))}
    </svg>
  )
}

export function DiagramCanvas({ layout, press }: { layout: Layout; press: Press }) {
  const { width, height, boxes, labels } = layout

  return (
    <div className="relative mx-auto" style={{ width, height }}>
      <Lines {...layout} />
      {labels.map((label, index) => (
        <Words key={index} {...label} />
      ))}
      {boxes.map((box) => (
        // The base and a related entity can be the same one, in two boxes.
        <Boxed key={`${box.kind}:${box.id}`} box={box} press={press} />
      ))}
    </div>
  )
}
