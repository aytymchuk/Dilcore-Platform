import type { z } from 'zod'

import { ErrorCodes, failure, type Result, success } from '@/shared/result/result'

import { connectionLostMessage, problemErrors, timeoutMessage } from './problemDetails'

// Longer than the BFF waits for the API, so that its answer arrives first.
const answerTimeout = 130_000

export type ApiClientOptions = {
  fetch: typeof fetch
  getTenant: () => string | undefined
  basePath?: string
  timeoutMs?: number
}

export type ApiClient = {
  get<T>(path: string, schema: z.ZodType<T>, signal?: AbortSignal): Promise<Result<T>>
  post<T>(
    path: string,
    body: unknown,
    schema: z.ZodType<T>,
    signal?: AbortSignal,
  ): Promise<Result<T>>
  put<T>(
    path: string,
    body: unknown,
    schema: z.ZodType<T>,
    signal?: AbortSignal,
  ): Promise<Result<T>>
}

const unreadable = Symbol('unreadable')
// Headers.set throws on other characters, which no tenant name has.
const headerValue = /^[\x20-\x7e]+$/

function requestHeaders(tenant: string | undefined, hasBody: boolean) {
  // The BFF rejects API requests without this header, which other sites cannot send.
  const headers = new Headers({ Accept: 'application/json', 'X-CSRF': '1' })

  if (tenant && headerValue.test(tenant)) {
    headers.set('x-tenant', tenant)
  }

  if (hasBody) {
    headers.set('Content-Type', 'application/json')
  }

  return headers
}

// An empty body reads as undefined. `null` is valid JSON, so it cannot stand for a bad body.
async function readBody(response: Response): Promise<unknown> {
  const text = await response.text()

  if (!text) {
    return undefined
  }

  if (!response.headers.get('Content-Type')?.includes('json')) {
    return unreadable
  }

  try {
    return JSON.parse(text)
  } catch {
    return unreadable
  }
}

async function toResult<T>(response: Response, schema: z.ZodType<T>): Promise<Result<T>> {
  const body = await readBody(response)

  if (!response.ok) {
    return failure(...problemErrors(body, response.status))
  }

  const parsed = body === unreadable ? undefined : schema.safeParse(body)

  if (parsed?.success) {
    return success(parsed.data)
  }

  return failure({
    code: ErrorCodes.invalidResponse,
    message: 'The server sent an unexpected response.',
    status: response.status,
  })
}

function transportError(error: unknown) {
  const reason = error instanceof DOMException ? error.name : undefined

  if (reason === 'AbortError') {
    return { code: ErrorCodes.cancelled, message: 'The request was cancelled.' }
  }

  if (reason === 'TimeoutError') {
    return { code: ErrorCodes.timeout, message: timeoutMessage }
  }

  return { code: ErrorCodes.network, message: connectionLostMessage }
}

// Ends when the caller gives up or the server takes too long, whichever comes first.
function limited(signal: AbortSignal | null | undefined, timeoutMs: number) {
  const timeout = AbortSignal.timeout(timeoutMs)

  return signal ? AbortSignal.any([signal, timeout]) : timeout
}

export function createApiClient(options: ApiClientOptions): ApiClient {
  const { fetch, getTenant, basePath = '/api', timeoutMs = answerTimeout } = options

  async function send<T>(path: string, schema: z.ZodType<T>, init: RequestInit) {
    const headers = requestHeaders(getTenant(), init.body !== undefined)

    try {
      const signal = limited(init.signal, timeoutMs)
      const response = await fetch(`${basePath}${path}`, { ...init, headers, signal })

      return await toResult(response, schema)
    } catch (error) {
      return failure(transportError(error))
    }
  }

  return {
    get: (path, schema, signal) => send(path, schema, { method: 'GET', signal }),
    post: (path, body, schema, signal) =>
      send(path, schema, { method: 'POST', body: JSON.stringify(body), signal }),
    put: (path, body, schema, signal) =>
      send(path, schema, { method: 'PUT', body: JSON.stringify(body), signal }),
  }
}
