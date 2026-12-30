import { type RefObject, useRef, useState } from 'react'

// A popup, and what had the focus when it opened. When that is gone, what `fallback` finds in the
// container gets the focus.
export function usePopup<T>(container: RefObject<HTMLElement | null>, fallback: string) {
  const [popup, setPopup] = useState<T>()
  const opener = useRef<HTMLElement>(null)

  function open(next: T) {
    opener.current = document.activeElement as HTMLElement
    setPopup(() => next)
  }

  function giveBack(event: Event) {
    event.preventDefault()
    const isThere = opener.current?.isConnected
    const target = isThere ? opener.current : container.current?.querySelector(fallback)
    ;(target as HTMLElement | null)?.focus()
  }

  return { popup, open, close: () => setPopup(undefined), giveBack }
}
