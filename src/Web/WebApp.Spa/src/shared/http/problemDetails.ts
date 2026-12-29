import { z } from 'zod'

import { type AppError, ErrorCodes } from '@/shared/result/result'

const blockersSchema = z.object({
  total: z.number(),
  items: z.array(
    z.object({
      id: z.string(),
      name: z.string(),
      kind: z.string(),
      relatedId: z.string().nullish(),
      relatedName: z.string().nullish(),
    }),
  ),
})

// The API sends `errors` as a list for failed results, and per field for request validation.
const problemSchema = z.object({
  title: z.string().optional(),
  detail: z.string().optional(),
  errorCode: z.string().optional(),
  traceId: z.string().optional(),
  errors: z
    .union([z.array(z.object({ message: z.string() })), z.record(z.string(), z.array(z.string()))])
    .optional(),
  blockers: blockersSchema.optional(),
})

type Problem = z.infer<typeof problemSchema>

export const timeoutMessage = 'The server took too long to answer.'
export const unavailableMessage = 'The server is unavailable. Try again in a moment.'
export const connectionLostMessage = 'The connection was lost. Check your network.'

// The server or the gateway gave up, so their texts say nothing the user can act on.
const noAnswerMessages: Record<number, string> = {
  408: timeoutMessage,
  502: unavailableMessage,
  503: unavailableMessage,
  504: timeoutMessage,
}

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
  const noAnswer = noAnswerMessages[status]
  if (noAnswer) {
    return [{ code, message: noAnswer, status }]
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

  return [{ code, message, status, ...(problem.blockers && { blockers: problem.blockers }) }]
}

export function problemErrors(body: unknown, status: number): AppError[] {
  const problem = problemSchema.safeParse(body)

  return toErrors(problem.success ? problem.data : {}, status)
}
