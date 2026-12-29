import { useContext, useEffect, useRef } from 'react'

import { CoveredContext } from './loaderContext'

// Where a page starts. `autoFocus` does nothing under the full-screen loader, which may still be
// there when a page arrives, so this waits until the page is uncovered.
export function useStartFocus<T extends HTMLElement>(isWanted = false) {
  const target = useRef<T>(null)
  const isCovered = useContext(CoveredContext)
  const isDone = useRef(false)
  const isDue = isWanted && isCovered === false

  useEffect(() => {
    if (isDue && isDone.current === false) {
      isDone.current = true
      target.current?.focus()
    }
  }, [isDue])

  return target
}
