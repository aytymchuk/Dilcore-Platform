import { useSyncExternalStore } from 'react'

// Tailwind's `md`, below which the menu moves to the bottom of the screen.
const wide = '(width >= 48rem)'

function subscribe(onChange: () => void) {
  const query = window.matchMedia(wide)
  query.addEventListener('change', onChange)

  return () => query.removeEventListener('change', onChange)
}

export function useIsWide() {
  return useSyncExternalStore(subscribe, () => window.matchMedia(wide).matches)
}
