import { useState } from 'react'
import { Link } from 'react-router'

import { Popover, PopoverContent, PopoverTrigger } from '@/shared/ui/popover'

import { IconTooltip } from './IconTooltip'
import type { MenuItem, TopMenuItem } from './menu'
import { MenuTree, type TreeProps } from './MenuTree'
import { rowStyles } from './rowStyles'

type Props = TreeProps & { item: TopMenuItem & { items: MenuItem[] } }

// The item's own page, or its name when it has none.
function FlyoutHead({ item, trail, onNavigate }: Props) {
  if (item.to === undefined) {
    return <p className="px-3 py-2 font-medium">{item.label}</p>
  }

  const isCurrent = trail.at(-1) === item.id

  return (
    <Link
      to={item.to}
      aria-current={isCurrent ? 'page' : undefined}
      onClick={onNavigate}
      className={rowStyles(isCurrent)}
    >
      {item.label}
    </Link>
  )
}

export function Flyout(props: Props) {
  const { item, trail } = props
  const [isOpen, setOpen] = useState(false)
  const [isHinting, setHinting] = useState(false)
  const holdsCurrent = trail.includes(item.id)
  const close = () => setOpen(false)

  return (
    <Popover open={isOpen} onOpenChange={setOpen}>
      <IconTooltip label={item.label} isOpen={isHinting && !isOpen} onOpenChange={setHinting}>
        <PopoverTrigger
          aria-label={item.label}
          aria-current={holdsCurrent ? 'true' : undefined}
          className={rowStyles(holdsCurrent, 'w-10 justify-center px-0')}
        >
          <item.icon className="size-4" />
        </PopoverTrigger>
      </IconTooltip>
      <PopoverContent side="right" align="start" aria-label={item.label} className="w-52">
        <div className="flex flex-col gap-1">
          <FlyoutHead {...props} onNavigate={close} />
          <MenuTree {...props} items={item.items} onNavigate={close} />
        </div>
      </PopoverContent>
    </Popover>
  )
}
