import { Toaster as Sonner } from 'sonner'

import { useTheme } from '@/shared/theme/themeContext'

export function Toaster() {
  const { theme } = useTheme()

  return <Sonner theme={theme} richColors closeButton />
}
