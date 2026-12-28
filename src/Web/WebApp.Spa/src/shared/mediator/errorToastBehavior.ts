import type { Notifier } from '@/shared/notifications/notifier'
import {
  accessDeniedTitle,
  type AppError,
  ErrorCodes,
  isForbidden,
  type Result,
} from '@/shared/result/result'

import type { Behavior, BehaviorContext } from './mediator'

// Neither of these is a failure the user has to read about.
const silent: string[] = [ErrorCodes.cancelled, ErrorCodes.signingIn]

// The request may have reached the server, so nobody knows whether it was done.
const unknownOutcomeCodes: string[] = [ErrorCodes.timeout, ErrorCodes.network]
// 502 too: the connection may have broken after the server had done the work.
const unknownOutcomeStatuses = [408, 502, 504]
export const mayBeDone = 'Your change may still have been saved. Check before trying again.'

function commandMessage(error: AppError) {
  if (isForbidden(error)) {
    return accessDeniedTitle
  }

  const { code, status, message } = error
  const isUnknown =
    unknownOutcomeCodes.includes(code) || unknownOutcomeStatuses.includes(status ?? 0)

  return isUnknown ? `${message} ${mayBeDone}` : message
}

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
    toastsFor(result, type).forEach((error) => notifier.error(commandMessage(error)))

    return result
  }
}
