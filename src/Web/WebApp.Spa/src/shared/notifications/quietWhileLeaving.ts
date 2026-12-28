import type { Notifier } from './notifier'

// Leaving the page aborts its requests, and a browser may report that as a lost connection.
export function quietWhileLeaving(page: EventTarget, notifier: Notifier): Notifier {
  let isLeaving = false
  page.addEventListener('pagehide', () => void (isLeaving = true))
  page.addEventListener('pageshow', () => void (isLeaving = false))

  return {
    error(...message) {
      if (isLeaving) {
        return
      }

      notifier.error(...message)
    },
    success: (...message) => notifier.success(...message),
  }
}
