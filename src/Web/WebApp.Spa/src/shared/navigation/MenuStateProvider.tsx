import { type ReactNode, useCallback, useState } from 'react'

import { useServices } from '@/shared/di/ServicesProvider'

import { MenuContext } from './menuContext'

function useHolds() {
  const [holds, setHolds] = useState<symbol[]>([])

  const hold = useCallback(() => {
    const own = Symbol()
    setHolds((all) => [...all, own])

    return () => setHolds((all) => all.filter((other) => other !== own))
  }, [])
  const clear = useCallback(() => setHolds([]), [])

  return { isHeld: holds.length > 0, hold, clear }
}

// Give it `key={userId}`, so that each user gets their own choice.
export function MenuStateProvider({ userId, children }: { userId: string; children: ReactNode }) {
  const { menuStore } = useServices()
  const [isChosen, setChosen] = useState(() => menuStore.isCollapsed(userId))
  const { isHeld, hold, clear } = useHolds()
  const isCollapsed = isChosen || isHeld

  // A press is the person's newest choice, so it also ends the holds.
  function toggle() {
    const next = !isCollapsed
    menuStore.setCollapsed(userId, next)
    setChosen(next)
    clear()
  }

  return <MenuContext value={{ isCollapsed, toggle, collapseForNow: hold }}>{children}</MenuContext>
}
