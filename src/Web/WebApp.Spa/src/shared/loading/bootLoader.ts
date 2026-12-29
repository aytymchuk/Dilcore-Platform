import { showAfter } from './timings'

const bootLoaderId = 'boot-loader'

// When loading began, and when the loader came on screen. Neither is set when nothing is loading.
export type LoaderTimes = { since?: number; shownAt?: number }

// index.html has a copy of the loader for the time before the code arrives. It has been waiting
// since the page was opened, `elapsed` milliseconds ago, so the delay is not started again.
export function bootLoaderTimes(page: Document, elapsed = performance.now()): LoaderTimes {
  if (page.getElementById(bootLoaderId) === null) {
    return {}
  }

  const since = Date.now() - elapsed

  return elapsed >= showAfter ? { since, shownAt: since + showAfter } : { since }
}

export function removeBootLoader(page: Document) {
  page.getElementById(bootLoaderId)?.remove()
}
