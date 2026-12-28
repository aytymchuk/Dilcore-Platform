import { useContext, useLayoutEffect, useRef } from 'react'

import { LoaderContext, type ScreenRequest } from './loaderContext'

function useAskForLoader() {
  const ask = useContext(LoaderContext)

  if (ask === null) {
    throw new Error('ScreenLoading needs a LoaderProvider around it.')
  }

  return ask
}

// Renders nothing itself: while it is mounted, the app's one full-screen loader is wanted.
export function ScreenLoading({ title, onCancel }: ScreenRequest) {
  const ask = useAskForLoader()
  const cancel = useRef(onCancel)
  const canCancel = onCancel !== undefined

  // Kept aside, so that a new function on every render does not ask again.
  useLayoutEffect(() => void (cancel.current = onCancel))
  useLayoutEffect(
    () => ask({ title, onCancel: canCancel ? () => cancel.current?.() : undefined }),
    [ask, title, canCancel],
  )

  return null
}
