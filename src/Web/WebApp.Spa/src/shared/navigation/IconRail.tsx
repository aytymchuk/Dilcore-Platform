import { Link } from 'react-router'

import { Flyout } from './Flyout'
import { IconTooltip } from './IconTooltip'
import { hasItems, type MenuGroup, type TopMenuItem } from './menu'
import type { TreeProps } from './MenuTree'
import { rowStyles } from './rowStyles'

function IconLink({ item, trail }: TreeProps & { item: TopMenuItem }) {
  const isCurrent = trail.at(-1) === item.id

  return (
    <IconTooltip label={item.label}>
      <Link
        to={item.to!}
        aria-label={item.label}
        aria-current={isCurrent ? 'page' : undefined}
        className={rowStyles(isCurrent, 'w-10 justify-center px-0')}
      >
        <item.icon className="size-4" />
      </Link>
    </IconTooltip>
  )
}

function RailItem({ item, ...tree }: TreeProps & { item: TopMenuItem }) {
  return (
    <li>
      {hasItems(item) ? <Flyout {...tree} item={item} /> : <IconLink {...tree} item={item} />}
    </li>
  )
}

// The collapsed menu: an icon for each top-level item, and a line in place of each heading.
export function IconRail({ menu, ...tree }: TreeProps & { menu: MenuGroup[] }) {
  return (
    <div className="flex flex-col items-center gap-2">
      {menu.map((group, index) => (
        <ul key={group.heading ?? index} className="flex flex-col items-center gap-1">
          {group.heading && <li role="separator" className="mb-1 h-px w-8 bg-border" />}
          {group.items.map((item) => (
            <RailItem key={item.id} {...tree} item={item} />
          ))}
        </ul>
      ))}
    </div>
  )
}
