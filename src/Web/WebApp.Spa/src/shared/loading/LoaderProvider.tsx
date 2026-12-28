import type { ReactNode } from 'react'

import { FullScreenLoader } from './FullScreenLoader'
import { LoaderContext } from './loaderContext'
import { useLoader } from './useLoader'

// Owns the only full-screen loader, so that it stays one loader over several requests.
export function LoaderProvider({ children }: { children: ReactNode }) {
  const { state, ask } = useLoader()
  const isShown = state.shownAt !== undefined

  return (
    <LoaderContext value={ask}>
      <div inert={isShown}>{children}</div>
      {/* Always there, so that screen readers hear what appears in it. */}
      <div role="status">
        {isShown && (
          <FullScreenLoader
            title={state.title}
            since={state.since}
            onCancel={state.requests.at(-1)?.onCancel}
          />
        )}
      </div>
    </LoaderContext>
  )
}
