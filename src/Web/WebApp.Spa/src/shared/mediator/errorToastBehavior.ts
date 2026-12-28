import type { Notifier } from '@/shared/notifications/notifier'
import { type AppError, ErrorCodes, type Result } from '@/shared/result/result'

import type { Behavior, BehaviorContext } from './mediator'

// Neither of these is a failure the user has to read about.
const silent: string[] = [ErrorCodes.cancelled, ErrorCodes.signingIn]

function isToast(error: AppError, type: BehaviorContext['type']) {
  const isShownByForm = type.showsFieldErrors === true && error.fieldErrors !== undefined

  return !silent.includes(error.code) && !isShownByForm
}

function toastsFor(result: Result<unknown>, type: BehaviorContext['type']) {
  // A failed query is shown where its data would be, with a way to try again.
  if (result.ok || type.kind === 'query') {
    return []
  }

  return result.errors.filter((error) => isToast(error, type))
}

export function errorToastBehavior(notifier: Notifier): Behavior {
  return async ({ type }, next) => {
    const result = await next()
    toastsFor(result, type).forEach((error) => notifier.error(error.message))

    return result
  }
}
