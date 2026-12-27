export type Theme = 'light' | 'dark'

export type ThemeStore = {
  load(): Theme | undefined
  save(theme: Theme): void
}

const storageKey = 'dilcore.theme'

// Storage can be blocked by the browser. The theme then lasts until the page is closed.
export function createThemeStore(
  getStorage: () => Pick<Storage, 'getItem' | 'setItem'>,
): ThemeStore {
  return {
    load() {
      try {
        const saved = getStorage().getItem(storageKey)
        return saved === 'light' || saved === 'dark' ? saved : undefined
      } catch {
        return undefined
      }
    },
    save(theme) {
      try {
        getStorage().setItem(storageKey, theme)
      } catch {
        // Nothing to do: see above.
      }
    },
  }
}
