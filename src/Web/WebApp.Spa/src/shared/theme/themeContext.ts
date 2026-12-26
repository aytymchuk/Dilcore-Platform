import { createContext, useContext } from 'react'

import type { Theme } from './themeStore'

export type ThemeContextValue = {
  theme: Theme
  toggle(): void
}

export const ThemeContext = createContext<ThemeContextValue | undefined>(undefined)

export function useTheme() {
  const value = useContext(ThemeContext)

  if (!value) {
    throw new Error('ThemeProvider is missing.')
  }

  return value
}
