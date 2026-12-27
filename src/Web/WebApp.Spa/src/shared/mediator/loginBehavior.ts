import type { LoginRedirect } from '@/shared/auth/loginRedirect'
import { ErrorCodes, failure, type Result } from '@/shared/result/result'

import type { Behavior } from './mediator'

function isSignedOut(result: Result<unknown>) {
  return !result.ok && result.errors.some((error) => error.status === 401)
}

export function loginBehavior(login: LoginRedirect): Behavior {
  return async (_, next) => {
    const result = await next()
    if (isSignedOut(result) && login.start()) {
      return failure({ code: ErrorCodes.signingIn, message: 'Signing you in…' })
    }

    return result
  }
}
