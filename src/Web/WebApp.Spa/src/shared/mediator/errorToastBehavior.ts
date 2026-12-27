import type { Notifier } from '@/shared/notifications/notifier'
import { ErrorCodes } from '@/shared/result/result'

import type { Behavior } from './mediator'

export function errorToastBehavior(notifier: Notifier): Behavior {
  return async (_, next) => {
    const result = await next()

    if (!result.ok) {
      result.errors
        .filter((error) => error.code !== ErrorCodes.cancelled)
        .forEach((error) => notifier.error(error.message))
    }

    return result
  }
}
