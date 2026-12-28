import { expect, test, vi } from 'vitest'
import { z } from 'zod'

import { ErrorCodes } from '@/shared/result/result'

import { createApiClient } from './apiClient'

const userSchema = z.object({ name: z.string() })

function json(body: unknown, status = 200, contentType = 'application/json') {
  return new Response(JSON.stringify(body), { status, headers: { 'Content-Type': contentType } })
}

function problem(body: unknown, status: number) {
  return json(body, status, 'application/problem+json')
}

function clientReturning(response: Response | Error, tenant?: string) {
  const fetch = vi.fn<typeof globalThis.fetch>(async () => {
    if (response instanceof Error) {
      throw response
    }

    return response
  })
  const api = createApiClient({ fetch, getTenant: () => tenant })

  return { api, fetch }
}

function sentRequest(fetch: ReturnType<typeof clientReturning>['fetch']) {
  const [url, init] = fetch.mock.calls[0]

  return { url, init: init!, headers: new Headers(init!.headers) }
}

async function errorsFor(response: Response | Error) {
  const { api } = clientReturning(response)
  const result = await api.get('/users/me', userSchema)

  return result.ok ? [] : result.errors
}

test('Get_ValidResponse_ReturnsParsedValue', async () => {
  // Arrange
  const { api } = clientReturning(json({ name: 'Ada', extra: true }))

  // Act
  const result = await api.get('/users/me', userSchema)

  // Assert
  expect(result).toEqual({ ok: true, value: { name: 'Ada' } })
})

test('Get_Always_SendsCsrfHeaderToApiPath', async () => {
  // Arrange
  const { api, fetch } = clientReturning(json({ name: 'Ada' }))

  // Act
  await api.get('/users/me', userSchema)

  // Assert
  const { url, init, headers } = sentRequest(fetch)
  expect(url).toBe('/api/users/me')
  expect(init.method).toBe('GET')
  expect(headers.get('X-CSRF')).toBe('1')
  expect(headers.has('x-tenant')).toBe(false)
  expect(headers.has('Content-Type')).toBe(false)
})

test('Get_InWorkspace_SendsTenantHeader', async () => {
  // Arrange
  const { api, fetch } = clientReturning(json({ name: 'Ada' }), 'acme')

  // Act
  await api.get('/tenants/current', userSchema)

  // Assert
  expect(sentRequest(fetch).headers.get('x-tenant')).toBe('acme')
})

test('Post_WithBody_SendsJsonAndSignal', async () => {
  // Arrange
  const { api, fetch } = clientReturning(json({ name: 'Ada' }))
  const { signal } = new AbortController()

  // Act
  await api.post('/users/register', { name: 'Ada' }, userSchema, signal)

  // Assert
  const { init, headers } = sentRequest(fetch)
  expect(init).toMatchObject({ method: 'POST', body: '{"name":"Ada"}' })
  expect(headers.get('Content-Type')).toBe('application/json')
})

test('Post_EmptyResponse_MatchesUndefinedSchema', async () => {
  // Arrange
  const { api } = clientReturning(new Response(null, { status: 204 }))

  // Act
  const result = await api.post('/tenants', {}, z.undefined())

  // Assert
  expect(result).toEqual({ ok: true, value: undefined })
})

test.each([
  ['WrongShape', json({ name: 1 })],
  ['HtmlPage', new Response('<!doctype html>', { headers: { 'Content-Type': 'text/html' } })],
  ['BrokenJson', new Response('{', { headers: { 'Content-Type': 'application/json' } })],
  ['EmptyBody', new Response(null, { status: 200 })],
])('Get_%s_FailsAsInvalidResponse', async (_, response) => {
  // Act
  const errors = await errorsFor(response)

  // Assert
  expect(errors).toMatchObject([{ code: ErrorCodes.invalidResponse, status: response.status }])
})

test.each([
  ['Html', new Response('<h1>', { headers: { 'Content-Type': 'text/html' } })],
  ['BrokenJson', new Response('{', { headers: { 'Content-Type': 'application/json' } })],
])('Get_%sForNullableSchema_FailsAsInvalidResponse', async (_, response) => {
  // Arrange
  const { api } = clientReturning(response)

  // Act
  const result = await api.get('/users/me', userSchema.nullable())

  // Assert
  expect(result).toMatchObject({ ok: false, errors: [{ code: ErrorCodes.invalidResponse }] })
})

test('Get_JsonNullForNullableSchema_Succeeds', async () => {
  // Arrange
  const { api } = clientReturning(json(null))

  // Act
  const result = await api.get('/users/me', userSchema.nullable())

  // Assert
  expect(result).toEqual({ ok: true, value: null })
})

test('Get_TenantThatCannotBeAHeader_SendsRequestWithoutIt', async () => {
  // Arrange
  const { api, fetch } = clientReturning(json({ name: 'Ada' }), 'ацме')

  // Act
  const result = await api.get('/tenants/current', userSchema)

  // Assert
  expect(result.ok).toBe(true)
  expect(sentRequest(fetch).headers.has('x-tenant')).toBe(false)
})

test('Get_ResultProblem_ReturnsEveryError', async () => {
  // Arrange
  const body = {
    title: 'Conflict',
    detail: 'First',
    errorCode: 'CONFLICT',
    errors: [{ message: 'First' }, { message: 'Second' }],
  }

  // Act
  const errors = await errorsFor(problem(body, 409))

  // Assert
  expect(errors).toEqual([
    { code: 'CONFLICT', message: 'First', status: 409 },
    { code: 'CONFLICT', message: 'Second', status: 409 },
  ])
})

test('Get_ValidationProblem_ReturnsFieldErrors', async () => {
  // Arrange
  const fieldErrors = { email: ['Email is required'] }
  const body = {
    detail: 'One or more validation errors occurred.',
    errorCode: 'DATA_VALIDATION_FAILED',
    errors: fieldErrors,
  }

  // Act
  const errors = await errorsFor(problem(body, 400))

  // Assert
  expect(errors).toEqual([
    {
      code: 'DATA_VALIDATION_FAILED',
      message: 'One or more validation errors occurred.',
      status: 400,
      fieldErrors,
    },
  ])
})

test.each([
  ['TitleOnly', problem({ title: 'Forbidden here' }, 403), 'Forbidden here'],
  ['EmptyUnauthorized', new Response(null, { status: 401 }), 'You are not signed in.'],
  ['UnknownShape', problem({ detail: 5 }, 400), 'The request failed (HTTP 400).'],
  ['ServerFault', problem({ detail: 'secret' }, 500), 'Something went wrong on the server.'],
  [
    'ServerFaultWithTrace',
    problem({ detail: 'secret', traceId: 'abc' }, 500),
    'Something went wrong on the server. Reference: abc',
  ],
  [
    'HtmlBadGateway',
    new Response('<h1>', { status: 502 }),
    'The server is unavailable. Try again in a moment.',
  ],
  [
    'Unavailable',
    problem({ detail: 'x' }, 503),
    'The server is unavailable. Try again in a moment.',
  ],
  ['Timeout408', problem({ detail: 'x' }, 408), 'The server took too long to answer.'],
  ['GatewayTimeout', problem({ detail: 'x' }, 504), 'The server took too long to answer.'],
  ['EmptyErrorList', problem({ detail: 'Nope', errors: [] }, 400), 'Nope'],
])('Get_%s_FailsWithReadableMessage', async (_, response, message) => {
  // Act
  const errors = await errorsFor(response)

  // Assert
  expect(errors).toMatchObject([{ message, status: response.status }])
})

test.each([
  ['NetworkFailure', new TypeError('fetch failed'), ErrorCodes.network],
  ['Abort', new DOMException('aborted', 'AbortError'), ErrorCodes.cancelled],
  ['Timeout', new DOMException('late', 'TimeoutError'), ErrorCodes.timeout],
])('Get_%s_ReturnsFailedResult', async (_, thrown, code) => {
  // Act
  const errors = await errorsFor(thrown)

  // Assert
  expect(errors).toMatchObject([{ code }])
})

function neverAnswering() {
  return vi.fn<typeof globalThis.fetch>(
    (_, init) =>
      new Promise((_resolve, reject) => {
        init!.signal!.addEventListener('abort', () => reject(init!.signal!.reason))
      }),
  )
}

test('Get_NoAnswerInTime_FailsAsTimeout', async () => {
  // Arrange
  const api = createApiClient({
    fetch: neverAnswering(),
    getTenant: () => undefined,
    timeoutMs: 20,
  })

  // Act
  const result = await api.get('/users/me', userSchema)

  // Assert
  expect(result).toMatchObject({ errors: [{ code: ErrorCodes.timeout }] })
})

test('Get_CancelledByTheCaller_FailsAsCancelled', async () => {
  // Arrange
  const api = createApiClient({ fetch: neverAnswering(), getTenant: () => undefined })
  const controller = new AbortController()

  // Act
  const pending = api.get('/users/me', userSchema, controller.signal)
  controller.abort()
  const result = await pending

  // Assert
  expect(result).toMatchObject({ errors: [{ code: ErrorCodes.cancelled }] })
})

test.each([
  ['Timeout', 'TimeoutError', 'The server took too long to answer.'],
  ['LostConnection', 'NetworkError', 'The connection was lost. Check your network.'],
])('Get_%s_SaysWhatHappened', async (_, name, message) => {
  // Arrange
  const fetch = vi.fn<typeof globalThis.fetch>().mockRejectedValue(new DOMException('x', name))
  const api = createApiClient({ fetch, getTenant: () => undefined })

  // Act
  const result = await api.get('/users/me', userSchema)

  // Assert
  expect(result).toMatchObject({ errors: [{ message }] })
})
