import { z } from 'zod'

import { type AppError, ErrorCodes } from '@/shared/result/result'

// The API sends `errors` as a list for failed results, and per field for request validation.
const problemSchema = z.object({
  title: z.string().optional(),
  detail: z.string().optional(),
  errorCode: z.string().optional(),
  traceId: z.string().optional(),
  errors: z
    .union([z.array(z.object({ message: z.string() })), z.record(z.string(), z.array(z.string()))])
    .optional(),
})

type Problem = z.infer<typeof problemSchema>

export const noAnswerMessage = "The server didn't respond. Try again."

// The server or the gateway gave up waiting, so their texts say nothing the user can act on.
const noAnswerStatuses = [408, 502, 503, 504]

// The text of a server fault is for developers. The reference finds it in the logs.
function serverFaultMessage({ traceId }: Problem) {
  const message = 'Something went wrong on the server.'

  return traceId ? `${message} Reference: ${traceId}` : message
}

function defaultMessage(status: number) {
  return status === 401 ? 'You are not signed in.' : `The request failed (HTTP ${status}).`
}

function toErrors(problem: Problem, status: number): AppError[] {
  const { errors } = problem
  const code = problem.errorCode ?? ErrorCodes.unexpected
  if (noAnswerStatuses.includes(status)) {
    return [{ code, message: noAnswerMessage, status }]
  }

  if (status >= 500) {
    return [{ code, message: serverFaultMessage(problem), status }]
  }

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
