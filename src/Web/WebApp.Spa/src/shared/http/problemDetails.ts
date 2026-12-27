import { z } from 'zod'

import { type AppError, ErrorCodes } from '@/shared/result/result'

// The API sends `errors` as a list for failed results, and per field for request validation.
const problemSchema = z.object({
  title: z.string().optional(),
  detail: z.string().optional(),
  errorCode: z.string().optional(),
  errors: z
    .union([z.array(z.object({ message: z.string() })), z.record(z.string(), z.array(z.string()))])
    .optional(),
})

type Problem = z.infer<typeof problemSchema>

function defaultMessage(status: number) {
  return status === 401 ? 'You are not signed in.' : `The request failed (HTTP ${status}).`
}

function toErrors(problem: Problem, status: number): AppError[] {
  const { errors } = problem
  const code = problem.errorCode ?? ErrorCodes.unexpected
  const message = problem.detail ?? problem.title ?? defaultMessage(status)

  if (Array.isArray(errors) && errors.length > 0) {
    return errors.map((error) => ({ code, message: error.message, status }))
  }

  if (errors && !Array.isArray(errors)) {
    return [{ code, message, status, fieldErrors: errors }]
  }

  return [{ code, message, status }]
}

export function problemErrors(body: unknown, status: number): AppError[] {
  const problem = problemSchema.safeParse(body)

  return toErrors(problem.success ? problem.data : {}, status)
}
