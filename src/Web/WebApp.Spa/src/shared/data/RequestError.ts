import type { AppError } from '@/shared/result/result'

export class RequestError extends Error {
  readonly errors: AppError[]

  constructor(errors: AppError[]) {
    super(errors[0]?.message)
    this.name = 'RequestError'
    this.errors = errors
  }
}
