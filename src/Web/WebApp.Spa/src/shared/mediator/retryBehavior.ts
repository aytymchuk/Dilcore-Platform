import { type AppError, ErrorCodes, failure, type Result } from '@/shared/result/result'

import type { Behavior } from './mediator'

// What a server that is still starting answers, or the gateway in front of it.
const wakingStatuses = [408, 502, 503, 504]
const wakingCodes: string[] = [ErrorCodes.network, ErrorCodes.timeout]
const firstDelay = 1000
const longestDelay = 8000
// No new attempt starts after this long.
const patience = 150_000

export type RetryOptions = {
  wait?: (ms: number, signal?: AbortSignal) => Promise<void>
  now?: () => number
}

// Ends early when the caller gives up.
function pause(ms: number, signal?: AbortSignal) {
  return new Promise<void>((resolve) => {
    const timer = setTimeout(resolve, ms)
    signal?.addEventListener('abort', () => resolve(void clearTimeout(timer)), { once: true })
  })
}

function isWaking(error: AppError) {
  return wakingCodes.includes(error.code) || wakingStatuses.includes(error.status ?? 0)
}

function canSucceedLater(result: Result<unknown>) {
  return !result.ok && result.errors.some(isWaking)
}

function cancelled() {
  return failure({ code: ErrorCodes.cancelled, message: 'The request was cancelled.' })
}

// Only queries are repeated. A command may have been done although its answer was lost.
export function retryBehavior({ wait = pause, now = Date.now }: RetryOptions = {}): Behavior {
  return async ({ type, signal }, next) => {
    const isCommand = type.kind === 'command'
    if (isCommand) {
      return next()
    }

    const deadline = now() + patience
    let delay = firstDelay
    let result = await next()
    while (canSucceedLater(result) && now() + delay <= deadline) {
      await wait(delay, signal)
      if (signal?.aborted) {
        return cancelled()
      }

      // The wait can take far longer than asked, in a tab in the background for one.
      if (now() > deadline) {
        return result
      }

      delay = Math.min(delay * 2, longestDelay)
      result = await next()
    }

    return result
  }
}
