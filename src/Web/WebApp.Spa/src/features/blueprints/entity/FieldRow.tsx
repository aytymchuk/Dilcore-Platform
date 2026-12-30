import { cn } from 'cn'
import { ArrowDown, ArrowUp, ChevronDown, ChevronRight, Plus } from 'lucide-react'
import { useId } from 'react'

import { Button } from '@/shared/ui/button'

import type { Status } from './fieldChanges'
import { childrenOf, type DraftField } from './fieldDraft'
import type { RowErrors } from './fieldErrorPlaces'
import { fieldTypes, holdsFields } from './fieldTypes'
import { FromTag } from './FromTag'
import type { Tree } from './tree'

type Props = {
  tree: Tree
  field: DraftField
  depth: number
  index: number
  count: number
  // The base that the field comes from, on its top level.
  from?: string
}

const muted = 'text-[13px] text-muted-foreground'

// How far each level is indented.
const indent = 32

const tags: Record<Status, string> = { new: 'New', changed: 'Changed' }

function messagesOf(errors: RowErrors | undefined) {
  return Object.values(errors ?? {}).flat()
}

function Toggle({ tree, field }: Props) {
  if (holdsFields(field.type) === false) {
    return <span className="w-6 shrink-0" />
  }

  const isOpen = tree.isOpen(field.key)
  const Icon = isOpen ? ChevronDown : ChevronRight

  return (
    <button
      type="button"
      className="flex size-6 shrink-0 items-center justify-center rounded-sm outline-none focus-visible:ring-[3px] focus-visible:ring-ring/50 max-md:h-11"
      aria-label={`Fields in ${field.name}`}
      aria-expanded={isOpen}
      onClick={() => tree.toggle(field.key)}
    >
      <Icon aria-hidden="true" className="size-4" />
    </button>
  )
}

// The name and what there is to say about it. On a phone the type leads the second line.
function Texts({ tree, field, from, errorId }: Props & { errorId: string }) {
  const status = tree.status.get(field.key)
  const label = fieldTypes[field.type].label
  const second = tree.isWide
    ? field.description
    : [label, field.description].filter(Boolean).join(' · ')
  const messages = messagesOf(tree.errors.get(field.key))

  return (
    <div className="min-w-0 flex-1">
      <div className="flex flex-wrap items-baseline gap-x-2">
        <span className="font-medium break-all">{field.name}</span>
        <span className={cn(muted, 'break-all')}>{tree.names.get(field.key)?.shown}</span>
        {from && <FromTag base={from} />}
        {status && (
          <span className="text-[13px] font-semibold text-success-text">{tags[status]}</span>
        )}
      </div>
      {second && <div className={cn(muted, 'break-words')}>{second}</div>}
      {messages.length > 0 && (
        <p id={errorId} role="alert" className="text-sm text-destructive">
          {messages.join(' ')}
        </p>
      )}
    </div>
  )
}

function MoveButton({ tree, field, index, count, offset }: Props & { offset: -1 | 1 }) {
  const isAtEnd = offset < 0 ? index === 0 : index === count - 1
  const Icon = offset < 0 ? ArrowUp : ArrowDown

  return (
    <Button
      type="button"
      variant="outline"
      size="icon"
      className={cn(isAtEnd && 'cursor-default opacity-50')}
      aria-label={`Move ${field.name} ${offset < 0 ? 'up' : 'down'}`}
      aria-disabled={isAtEnd || undefined}
      onClick={(event) => !isAtEnd && tree.move(field.key, offset, event.currentTarget)}
    >
      <Icon aria-hidden="true" />
    </Button>
  )
}

function Actions(props: Props & { errorId: string }) {
  const { tree, field, errorId } = props
  const canMove = tree.isWide && tree.isViewOnly === false && tree.isSearching === false
  const word = tree.isViewOnly ? 'View' : 'Edit'
  // Keeps the columns of the rows with buttons.
  if (tree.isInherited) {
    return <div className="shrink-0 md:min-w-[142px]" />
  }

  return (
    <div className="flex shrink-0 justify-end gap-1 md:min-w-[142px]">
      {canMove && (
        <>
          <MoveButton {...props} offset={-1} />
          <MoveButton {...props} offset={1} />
        </>
      )}
      <Button
        type="button"
        variant="outline"
        className="max-md:h-11"
        aria-label={`${word} ${field.name}`}
        aria-describedby={tree.errors.has(field.key) ? errorId : undefined}
        onClick={() => tree.edit(field.key)}
      >
        {word}
      </Button>
    </div>
  )
}

function AddBelow({ tree, field, depth }: Props) {
  return (
    <li className="border-b py-1" style={{ paddingLeft: (depth + 1) * indent + 24 }}>
      <Button
        type="button"
        variant="link"
        className="h-auto max-w-full px-2 py-2 whitespace-normal text-primary-text max-md:min-h-11"
        onClick={() => tree.add(field.key)}
      >
        <Plus aria-hidden="true" />
        Add field to {field.name}
      </Button>
    </li>
  )
}

function Below(props: Props) {
  const { tree, field, depth } = props
  const shown = childrenOf(field).filter((child) => tree.isShown(child.key))
  const canChange = tree.isViewOnly === false && tree.isInherited !== true
  const canAdd = canChange && tree.isSearching === false

  return (
    <ul aria-label={`Fields in ${field.name}`}>
      {shown.map((child, index) => (
        <FieldRow
          key={child.key}
          tree={tree}
          field={child}
          depth={depth + 1}
          index={index}
          count={shown.length}
        />
      ))}
      {canAdd && <AddBelow {...props} />}
    </ul>
  )
}

export function FieldRow(props: Props) {
  const { tree, field, depth } = props
  const errorId = useId()
  const Icon = fieldTypes[field.type].icon

  return (
    <li aria-label={field.name}>
      <div
        className="flex items-center gap-2 border-b py-2.5"
        style={{ paddingLeft: depth * indent }}
      >
        <Toggle {...props} />
        <Icon aria-hidden="true" className="size-[18px] shrink-0 text-primary-text" />
        <Texts {...props} errorId={errorId} />
        {tree.isWide && (
          <span className="w-[150px] shrink-0 text-muted-foreground">
            {fieldTypes[field.type].label}
          </span>
        )}
        <Actions {...props} errorId={errorId} />
      </div>
      {holdsFields(field.type) && tree.isOpen(field.key) && <Below {...props} />}
    </li>
  )
}
