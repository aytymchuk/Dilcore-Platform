import type { Theme } from './themeStore'

export type SystemTheme = {
  current(): Theme
  subscribe(listener: () => void): () => void
}

type ColorSchemeQuery = Pick<MediaQueryList, 'matches' | 'addEventListener' | 'removeEventListener'>

export function createSystemTheme(matchMedia: (query: string) => ColorSchemeQuery): SystemTheme {
  const prefersDark = matchMedia('(prefers-color-scheme: dark)')

  return {
    current: () => (prefersDark.matches ? 'dark' : 'light'),
    subscribe(listener) {
      prefersDark.addEventListener('change', listener)
      return () => prefersDark.removeEventListener('change', listener)
    },
  }
}
