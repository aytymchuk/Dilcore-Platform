export type MenuStore = {
  isCollapsed(userId: string): boolean
  setCollapsed(userId: string, isCollapsed: boolean): void
}

function storageKey(userId: string) {
  return `dilcore.menu.${userId}`
}

// Storage can be blocked by the browser. The choice then lasts until the page is closed.
export function createMenuStore(getStorage: () => Pick<Storage, 'getItem' | 'setItem'>): MenuStore {
  return {
    isCollapsed(userId) {
      try {
        return getStorage().getItem(storageKey(userId)) === 'collapsed'
      } catch {
        return false
      }
    },
    setCollapsed(userId, isCollapsed) {
      try {
        getStorage().setItem(storageKey(userId), isCollapsed ? 'collapsed' : 'expanded')
      } catch {
        // Nothing to do: see above.
      }
    },
  }
}
