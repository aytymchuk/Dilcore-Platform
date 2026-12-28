export type LoginRedirect = {
  // False when signing in again would only loop, so that the error is shown instead.
  start(): boolean
}

export type LoginRedirectOptions = {
  assign: (url: string) => void
  getPath: () => string
  getStorage: () => Pick<Storage, 'getItem' | 'setItem'>
  now: () => number
}

const storageKey = 'dilcore.login-started'
// A sign-in that does not stick comes back within seconds, without the user doing anything.
const loopWindow = 10_000

export function createLoginRedirect(options: LoginRedirectOptions): LoginRedirect {
  const { assign, getPath, getStorage, now } = options
  let started = false

  // Storage can be blocked. Signing in still has to work then.
  function startedJustNow() {
    try {
      const storage = getStorage()
      const last = Number(storage.getItem(storageKey) ?? Number.NEGATIVE_INFINITY)

      if (now() - last < loopWindow) {
        return true
      }

      storage.setItem(storageKey, String(now()))
    } catch {
      return false
    }

    return false
  }

  return {
    start() {
      // Several requests can fail together, and one navigation serves them all.
      if (started) {
        return true
      }

      if (startedJustNow()) {
        return false
      }

      started = true
      assign(`/bff/login?returnUrl=${encodeURIComponent(getPath())}`)

      return true
    },
  }
}
