import type { ReactNode } from 'react'
import { useLocation } from 'react-router'

import { BottomMenu } from './BottomMenu'
import { currentTrail, type MenuGroup } from './menu'
import { SideMenu } from './SideMenu'
import { useIsWide } from './useIsWide'
import { useOpenBranches } from './useOpenBranches'

type Props = {
  // Names the menu to assistive technology.
  label: string
  menu: MenuGroup[]
  children: ReactNode
}

// The main menu of an area with the page it leads to: on the left, or at the bottom of a phone.
export function MainMenu({ label, menu, children }: Props) {
  const trail = currentTrail(menu, useLocation().pathname)
  const branches = useOpenBranches(trail)
  const isWide = useIsWide()
  const shared = { label, menu, trail, branches }

  // The places of the three are fixed, so that the page stays when the width changes.
  return (
    <div className={isWide ? 'flex min-h-0 flex-1' : 'flex min-h-0 flex-1 flex-col'}>
      {isWide && <SideMenu {...shared} />}
      <main className="min-h-0 min-w-0 flex-1 overflow-y-auto">{children}</main>
      {!isWide && <BottomMenu {...shared} />}
    </div>
  )
}
