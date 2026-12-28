import type { z } from 'zod'

import { ErrorCodes, failure, type Result, success } from '@/shared/result/result'

import { problemErrors } from './problemDetails'

export type ApiClientOptions = {
  fetch: typeof fetch
  getTenant: () => string | undefined
  basePath?: string
}

export type ApiClient = {
  get<T>(path: string, schema: z.ZodType<T>, signal?: AbortSignal): Promise<Result<T>>
  post<T>(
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
  if (error instanceof DOMException && error.name === 'AbortError') {
    return { code: ErrorCodes.cancelled, message: 'The request was cancelled.' }
  }

  return { code: ErrorCodes.network, message: 'The server could not be reached.' }
}

export function createApiClient(options: ApiClientOptions): ApiClient {
  const { fetch, getTenant, basePath = '/api' } = options

  async function send<T>(path: string, schema: z.ZodType<T>, init: RequestInit) {
    const headers = requestHeaders(getTenant(), init.body !== undefined)

    try {
      const response = await fetch(`${basePath}${path}`, { ...init, headers })

      return await toResult(response, schema)
    } catch (error) {
      return failure(transportError(error))
    }
  }

  return {
    get: (path, schema, signal) => send(path, schema, { method: 'GET', signal }),
    post: (path, body, schema, signal) =>
      send(path, schema, { method: 'POST', body: JSON.stringify(body), signal }),
  }
}
