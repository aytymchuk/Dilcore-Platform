import type { ReactNode } from 'react'
import { useLocation } from 'react-router'

import { currentTrail, type MenuGroup } from './menu'
import { SideMenu } from './SideMenu'
import { useOpenBranches } from './useOpenBranches'

type Props = {
  // Names the menu to assistive technology.
  label: string
  menu: MenuGroup[]
  children: ReactNode
}

// The main menu of an area, beside the page it leads to.
export function MainMenu({ label, menu, children }: Props) {
  const trail = currentTrail(menu, useLocation().pathname)
  const branches = useOpenBranches(trail)

  return (
    <div className="flex min-h-0 flex-1">
      <SideMenu label={label} menu={menu} trail={trail} branches={branches} />
      <main className="min-w-0 flex-1 overflow-y-auto">{children}</main>
    </div>
  )
}
