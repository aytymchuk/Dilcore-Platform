export const ErrorCodes = {
  cancelled: 'CANCELLED',
  invalidResponse: 'INVALID_RESPONSE',
  network: 'NETWORK_ERROR',
  signingIn: 'SIGNING_IN',
  timeout: 'TIMEOUT',
  unexpected: 'UNEXPECTED_ERROR',
} as const

export type AppError = {
  code: string
  message: string
  status?: number
  fieldErrors?: Record<string, string[]>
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
