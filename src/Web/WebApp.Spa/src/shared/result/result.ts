export const ErrorCodes = {
  cancelled: 'CANCELLED',
  invalidResponse: 'INVALID_RESPONSE',
  network: 'NETWORK_ERROR',
  signingIn: 'SIGNING_IN',
  timeout: 'TIMEOUT',
  unexpected: 'UNEXPECTED_ERROR',
} as const

// One thing that stands in the way of a change.
export type Blocker = {
  id: string
  name: string
  kind: string
  relatedId?: string | null
  relatedName?: string | null
}

// The list may be shorter than the total.
export type Blockers = { total: number; items: Blocker[] }

export type AppError = {
  code: string
  message: string
  status?: number
  fieldErrors?: Record<string, string[]>
  blockers?: Blockers
}

export type Result<T> = { ok: true; value: T } | { ok: false; errors: AppError[] }

export function success<T>(value: T): Result<T> {
  return { ok: true, value }
}

export function failure(...errors: AppError[]): Result<never> {
  return { ok: false, errors }
}

export const accessDeniedTitle = 'Access denied'

// The person may not do this. Signing in again would change nothing.
export function isForbidden({ status }: AppError) {
  return status === 403
}
