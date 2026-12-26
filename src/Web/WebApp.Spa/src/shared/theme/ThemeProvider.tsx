import { type ReactNode, useLayoutEffect, useState, useSyncExternalStore } from 'react'

import { useServices } from '@/shared/di/ServicesProvider'

import { ThemeContext } from './themeContext'

export function ThemeProvider({ children }: { children: ReactNode }) {
  const { themeStore, systemTheme } = useServices()
  const [chosen, setChosen] = useState(themeStore.load)
  const system = useSyncExternalStore(systemTheme.subscribe, systemTheme.current)
  const theme = chosen ?? system

  useLayoutEffect(() => {
    document.documentElement.classList.toggle('dark', theme === 'dark')
  }, [theme])

  function toggle() {
    const next = theme === 'dark' ? 'light' : 'dark'
    themeStore.save(next)
    setChosen(next)
  }

  return <ThemeContext value={{ theme, toggle }}>{children}</ThemeContext>
}
