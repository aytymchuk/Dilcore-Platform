import { useId } from 'react'

import type { MenuGroup } from './menu'
import { MenuTree, type TreeProps } from './MenuTree'

type Props = TreeProps & { menu: MenuGroup[] }

function Group({ group, ...tree }: TreeProps & { group: MenuGroup }) {
  const headingId = useId()

  return (
    <div role={group.heading && 'group'} aria-labelledby={group.heading && headingId}>
      {group.heading && (
        <p id={headingId} className="px-3 pb-1 text-[13px] leading-[18px] text-muted-foreground">
          {group.heading}
        </p>
      )}
      <MenuTree {...tree} items={group.items} />
    </div>
  )
}

export function MenuGroups({ menu, ...tree }: Props) {
  return (
    <div className="flex flex-col gap-4">
      {menu.map((group, index) => (
        <Group key={group.heading ?? index} {...tree} group={group} />
      ))}
    </div>
  )
}
