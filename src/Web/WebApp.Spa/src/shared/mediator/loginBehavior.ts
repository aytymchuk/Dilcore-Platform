import type { LoginRedirect } from '@/shared/auth/loginRedirect'
import { ErrorCodes, failure } from '@/shared/result/result'

import type { Behavior } from './mediator'

export function loginBehavior(login: LoginRedirect): Behavior {
  return async (_, next) => {
    const result = await next()
    const signedOut = !result.ok && result.errors.some((error) => error.status === 401)

    if (signedOut && login.start()) {
      return failure({ code: ErrorCodes.signingIn, message: 'Signing you in…' })
    }

    return result
  }
}
