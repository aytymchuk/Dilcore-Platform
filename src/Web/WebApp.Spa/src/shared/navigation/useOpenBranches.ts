import { useState } from 'react'

export type Branches = {
  isOpen(id: string): boolean
  setOpen(id: string, isOpen: boolean): void
}

function opened(chosen: Record<string, boolean>, ids: string[]) {
  return { ...chosen, ...Object.fromEntries(ids.map((id) => [id, true])) }
}

// The branches down to the current page open when it changes, and stay until they are closed.
export function useOpenBranches(trail: string[]): Branches {
  const key = trail.join('/')
  const [state, setState] = useState(() => ({ key, chosen: opened({}, trail) }))

  if (state.key !== key) {
    setState({ key, chosen: opened(state.chosen, trail) })
  }

  return {
    isOpen: (id) => state.chosen[id] ?? false,
    setOpen: (id, isOpen) =>
      setState((now) => ({ ...now, chosen: { ...now.chosen, [id]: isOpen } })),
  }
}
