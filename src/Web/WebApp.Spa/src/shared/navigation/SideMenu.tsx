import { cn } from 'cn'
import { PanelLeft } from 'lucide-react'

import { IconRail } from './IconRail'
import { IconTooltip } from './IconTooltip'
import type { MenuGroup } from './menu'
import { useMenuState } from './menuContext'
import { MenuGroups } from './MenuGroups'
import type { TreeProps } from './MenuTree'
import { rowStyles } from './rowStyles'

function ExpandButton({ onClick }: { onClick: () => void }) {
  return (
    <IconTooltip label="Expand menu">
      <button
        type="button"
        aria-label="Expand menu"
        onClick={onClick}
        className={rowStyles(false, 'w-10 justify-center px-0')}
      >
        <PanelLeft className="size-4" />
      </button>
    </IconTooltip>
  )
}

function CollapseButton({ onClick }: { onClick: () => void }) {
  return (
    <button type="button" onClick={onClick} className={rowStyles(false, 'w-full')}>
      <PanelLeft className="size-4" />
      Collapse menu
    </button>
  )
}

type Props = TreeProps & { label: string; menu: MenuGroup[] }

export function SideMenu({ label, ...tree }: Props) {
  const { isCollapsed, toggle } = useMenuState()
  const List = isCollapsed ? IconRail : MenuGroups

  return (
    <nav
      aria-label={label}
      className={cn('flex shrink-0 flex-col border-r bg-card', isCollapsed ? 'w-14' : 'w-56')}
    >
      <div className={cn('min-h-0 flex-1 overflow-y-auto py-4', isCollapsed ? 'px-1' : 'px-3')}>
        <List {...tree} />
      </div>
      <div className={cn('flex justify-center py-3', isCollapsed ? 'px-1' : 'px-3')}>
        {isCollapsed ? <ExpandButton onClick={toggle} /> : <CollapseButton onClick={toggle} />}
      </div>
    </nav>
  )
}
