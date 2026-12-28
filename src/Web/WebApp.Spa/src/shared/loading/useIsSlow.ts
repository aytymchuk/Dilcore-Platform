import { useEffect, useState } from 'react'

import { slowAfter } from './timings'

// Whether what started at `since` has been going on for long enough to explain the wait.
export function useIsSlow(since: number | undefined) {
  const [slowSince, setSlowSince] = useState<number>()

  useEffect(() => {
    if (since === undefined) {
      return
    }

    const left = Math.max(0, since + slowAfter - Date.now())
    const timer = setTimeout(() => setSlowSince(since), left)

    return () => clearTimeout(timer)
  }, [since])

  return since !== undefined && slowSince === since
}
