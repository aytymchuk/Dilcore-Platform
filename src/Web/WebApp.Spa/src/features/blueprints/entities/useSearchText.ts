import { useEffect, useEffectEvent, useState } from 'react'

// How long the typing has to stop before the search goes into the address.
const pause = 300

// The text of the search box, which follows the address and is followed by it.
export function useSearchText(committed: string, commit: (search: string) => void) {
  const [text, setText] = useState(committed)
  const [seen, setSeen] = useState(committed)
  const typed = text.trim()
  // By going back, by a link, or by clearing.
  const hasAddressMoved = seen !== committed
  if (hasAddressMoved) {
    setSeen(committed)
    // Keeps a space that was just typed after the word.
    setText(committed === typed ? text : committed)
  }

  const save = useEffectEvent((search: string) => {
    const isNew = search !== committed
    if (isNew) {
      commit(search)
    }
  })

  useEffect(() => {
    const timer = setTimeout(() => save(typed), pause)

    return () => clearTimeout(timer)
  }, [typed])

  return { text, setText }
}
