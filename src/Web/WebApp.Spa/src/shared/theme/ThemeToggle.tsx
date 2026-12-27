import { Moon, Sun } from 'lucide-react'

import { Button } from '@/shared/ui/button'

import { useTheme } from './themeContext'

export function ThemeToggle() {
  const { theme, toggle } = useTheme()
  const label = theme === 'dark' ? 'Switch to light theme' : 'Switch to dark theme'

  return (
    <Button variant="ghost" size="icon" aria-label={label} onClick={toggle}>
      {theme === 'dark' ? <Sun /> : <Moon />}
    </Button>
  )
}
