import { Ellipsis } from 'lucide-react'
import { useState } from 'react'
import { useLocation } from 'react-router'

import { BarButton, BarLabel, BarLink } from './BarItem'
import { hasItems, type MenuGroup, type TopMenuItem } from './menu'
import { MenuSheet } from './MenuSheet'
import type { Branches } from './useOpenBranches'

// The bar has room for these and for "More".
const barSize = 3

type Sheet = { pathname: string; opener: HTMLElement; at?: string }

// The sheet closes when the page changes, also by Back and Forward.
function useSheet() {
  const { pathname } = useLocation()
  const [sheet, setSheet] = useState<Sheet>()

  if (sheet && sheet.pathname !== pathname) {
    setSheet(undefined)
  }

  return {
    sheet,
    open: (opener: HTMLElement, at?: string) => setSheet({ pathname, opener, at }),
    close: () => setSheet(undefined),
  }
}

type ItemProps = {
  item: TopMenuItem
  trail: string[]
  onOpenBranch: (opener: HTMLElement, id: string) => void
}

function BottomItem({ item, trail, onOpenBranch }: ItemProps) {
  const holdsCurrent = trail[0] === item.id
  const label = <BarLabel icon={item.icon}>{item.label}</BarLabel>

  if (item.to === undefined) {
    return (
      <BarButton
        isCurrent={holdsCurrent}
        onClick={(event) => onOpenBranch(event.currentTarget, item.id)}
      >
        {label}
      </BarButton>
    )
  }

  const current = trail.length === 1 ? 'page' : 'true'

  return (
    <BarLink
      to={item.to}
      isCurrent={holdsCurrent}
      aria-current={holdsCurrent ? current : undefined}
    >
      {label}
    </BarLink>
  )
}

type Props = { label: string; menu: MenuGroup[]; trail: string[]; branches: Branches }

// The first items stay in reach at the bottom, and "More" opens the whole menu.
export function BottomMenu({ label, menu, trail, branches }: Props) {
  const { sheet, open, close } = useSheet()
  const items = menu.flatMap((group) => group.items)
  const shown = items.slice(0, barSize)
  const hasMore = items.length > barSize || items.some(hasItems)
  const isInMore = trail.length > 0 && !shown.some((item) => item.id === trail[0])

  function openBranch(opener: HTMLElement, id: string) {
    branches.setOpen(id, true)
    open(opener, id)
  }

  return (
    <nav aria-label={label} className="shrink-0 border-t bg-card">
      <ul className="flex">
        {shown.map((item) => (
          <li key={item.id} className="min-w-0 flex-1">
            <BottomItem item={item} trail={trail} onOpenBranch={openBranch} />
          </li>
        ))}
        {hasMore && (
          <li className="min-w-0 flex-1">
            <BarButton isCurrent={isInMore} onClick={(event) => open(event.currentTarget)}>
              <BarLabel icon={Ellipsis}>More</BarLabel>
            </BarButton>
          </li>
        )}
      </ul>
      {sheet && (
        <MenuSheet {...sheet} menu={menu} trail={trail} branches={branches} onClose={close} />
      )}
    </nav>
  )
}
