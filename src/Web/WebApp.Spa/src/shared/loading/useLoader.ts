import { useCallback, useEffect, useLayoutEffect, useState } from 'react'

import { bootLoaderTimes, removeBootLoader } from './bootLoader'
import type { AskForLoader } from './loaderContext'
import { initialState, nextStep, withoutRequest, withRequest } from './loaderState'

export function useLoader() {
  const [state, setState] = useState(() => initialState(bootLoaderTimes(document)))

  // This loader takes over from the static one before the browser paints again.
  useLayoutEffect(() => removeBootLoader(document), [])

  useEffect(() => {
    const step = nextStep(state)

    if (step === undefined) {
      return
    }

    const timer = setTimeout(() => setState(step.apply), step.delay)

    return () => clearTimeout(timer)
  }, [state])

  const ask: AskForLoader = useCallback((request) => {
    setState((current) => withRequest(current, request))

    return () => setState((current) => withoutRequest(current, request))
  }, [])

  return { state, ask }
}
