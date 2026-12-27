import type { Notifier } from '@/shared/notifications/notifier'
import { type AppError, ErrorCodes } from '@/shared/result/result'

import type { Behavior } from './mediator'

// Neither of these is a failure the user has to read about.
const silent: string[] = [ErrorCodes.cancelled, ErrorCodes.signingIn]

function isReadable(error: AppError) {
  return !silent.includes(error.code)
}

export function errorToastBehavior(notifier: Notifier): Behavior {
  return async (_, next) => {
    const result = await next()

    if (!result.ok) {
      result.errors.filter(isReadable).forEach((error) => notifier.error(error.message))
    }

    return result
  }
}
