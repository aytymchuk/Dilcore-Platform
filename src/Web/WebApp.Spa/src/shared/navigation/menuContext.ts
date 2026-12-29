import { createContext, useContext } from 'react'

export type MenuState = {
  isCollapsed: boolean
  toggle(): void
  // Collapses the menu for a while. The answer brings back the person's choice.
  collapseForNow(): () => void
}

export const MenuContext = createContext<MenuState | undefined>(undefined)

export function useMenuState() {
  const value = useContext(MenuContext)

  if (!value) {
    throw new Error('MenuStateProvider is missing.')
  }

  return value
}
