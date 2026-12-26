import type { AppError } from '@/shared/result/result'

export const genericErrorMessage = 'Something went wrong.'

export class RequestError extends Error {
  readonly errors: AppError[]

  constructor(errors: AppError[]) {
    super(errors[0]?.message || genericErrorMessage)
    this.name = 'RequestError'
    this.errors = errors
  }
}
