import { isForbidden, type Result } from '@/shared/result/result'

import type { Behavior } from './mediator'
import type { RequestType } from './requestType'

export type ForbiddenOptions = {
  // The request that `reload` sends again. Its own refusal must not start another one.
  permissions: Pick<RequestType<unknown, unknown>, 'name'>
  getTenant: () => string | undefined
  reload: (tenant: string) => void
}

function wasRefused(result: Result<unknown>) {
  return !result.ok && result.errors.some(isForbidden)
}

// A refusal may mean that the menus and buttons of the workspace are out of date.
export function forbiddenBehavior({ permissions, getTenant, reload }: ForbiddenOptions): Behavior {
  return async ({ type }, next) => {
    // Read before the request, as the person may have moved on when it answers.
    const tenant = getTenant()
    const result = await next()
    const isStale = type.name !== permissions.name && wasRefused(result)
    if (isStale && tenant) {
      reload(tenant)
    }

    return result
  }
}
