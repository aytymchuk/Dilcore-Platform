import type { ReactNode } from 'react'

import { FullScreenLoader } from './FullScreenLoader'
import { CoveredContext, LoaderContext, OpeningContext } from './loaderContext'
import { useLoader } from './useLoader'

// Owns the only full-screen loader, so that it stays one loader over several requests.
export function LoaderProvider({ children }: { children: ReactNode }) {
  const { state, ask } = useLoader()
  const isShown = state.shownAt !== undefined

  return (
    <LoaderContext value={ask}>
      <CoveredContext value={isShown}>
        <OpeningContext value={state.hasOpened !== true}>
          <div inert={isShown}>{children}</div>
        </OpeningContext>
      </CoveredContext>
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
