import { cn } from 'cn'
import { ChevronDown, ChevronUp } from 'lucide-react'
import { useId } from 'react'
import { Link } from 'react-router'

import { hasItems, type MenuItem } from './menu'
import { rowStyles } from './rowStyles'
import type { Branches } from './useOpenBranches'

export type TreeProps = {
  // The ids down to the item of the current page.
  trail: string[]
  branches: Branches
  // Called when a link is pressed, so that a menu that lies over the page can close.
  onNavigate?: () => void
  rowClassName?: string
}

// Items below the top level are indented under the text of their parent.
const indent = ['pl-3', 'pl-10', 'pl-17']

type ItemProps = TreeProps & { item: MenuItem; depth: number; listId: string }

function ItemLink({ item, depth, trail, branches, onNavigate, rowClassName }: ItemProps) {
  const Icon = item.icon
  const isCurrent = trail.at(-1) === item.id

  function follow() {
    branches.setOpen(item.id, true)
    onNavigate?.()
  }

  return (
    <Link
      to={item.to!}
      data-menu-item={item.id}
      aria-current={isCurrent ? 'page' : undefined}
      onClick={follow}
      className={rowStyles(isCurrent, cn('min-w-0 flex-1', indent[depth], rowClassName))}
    >
      {Icon && <Icon className="size-4 shrink-0" />}
      <span className="truncate">{item.label}</span>
    </Link>
  )
}

// The row of an item without a page: all of it opens and closes the branch.
function ItemToggle({ item, depth, branches, listId, rowClassName }: ItemProps) {
  const Icon = item.icon
  const isOpen = branches.isOpen(item.id)
  const Chevron = isOpen ? ChevronUp : ChevronDown

  return (
    <button
      type="button"
      data-menu-item={item.id}
      aria-expanded={isOpen}
      aria-controls={isOpen ? listId : undefined}
      onClick={() => branches.setOpen(item.id, !isOpen)}
      className={rowStyles(false, cn('min-w-0 flex-1', indent[depth], rowClassName))}
    >
      {Icon && <Icon className="size-4 shrink-0" />}
      <span className="flex-1 truncate text-left">{item.label}</span>
      <Chevron className="size-3.5 shrink-0" />
    </button>
  )
}

function Chevron({ item, branches, listId, rowClassName }: ItemProps) {
  const isOpen = branches.isOpen(item.id)
  const Icon = isOpen ? ChevronUp : ChevronDown

  return (
    <button
      type="button"
      aria-label={`Items in ${item.label}`}
      aria-expanded={isOpen}
      aria-controls={isOpen ? listId : undefined}
      onClick={() => branches.setOpen(item.id, !isOpen)}
      className={rowStyles(false, cn('w-9 shrink-0 justify-center px-0', rowClassName))}
    >
      <Icon className="size-3.5" />
    </button>
  )
}

function ItemRow(props: ItemProps) {
  if (props.item.to === undefined) {
    return <ItemToggle {...props} />
  }

  return (
    <div className="flex gap-1">
      <ItemLink {...props} />
      {hasItems(props.item) && <Chevron {...props} />}
    </div>
  )
}

function Branch(props: Omit<ItemProps, 'listId'>) {
  const { item, depth, branches } = props
  const listId = useId()

  return (
    <li>
      <ItemRow {...props} listId={listId} />
      {hasItems(item) && branches.isOpen(item.id) && (
        <MenuTree {...props} id={listId} items={item.items} depth={depth + 1} />
      )}
    </li>
  )
}

type Props = TreeProps & { items: MenuItem[]; depth?: number; id?: string }

export function MenuTree({ items, depth = 0, id, ...tree }: Props) {
  return (
    <ul id={id} className={cn('flex flex-col gap-1', depth > 0 && 'mt-1')}>
      {items.map((item) => (
        <Branch key={item.id} {...tree} item={item} depth={depth} />
      ))}
    </ul>
  )
}
