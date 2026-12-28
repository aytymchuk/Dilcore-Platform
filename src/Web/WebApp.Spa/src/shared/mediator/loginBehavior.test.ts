import { expect, test, vi } from 'vitest'

import { ErrorCodes, failure, type Result, success } from '@/shared/result/result'

import { loginBehavior } from './loginBehavior'
import { Mediator } from './mediator'
import { defineQuery } from './requestType'

const load = defineQuery<void, string>('test/load')
const unauthorized = failure({ code: 'X', message: 'Signed out', status: 401 })

async function send(result: Result<string>, redirects = true) {
  const login = { start: vi.fn(() => redirects) }
  const mediator = new Mediator([loginBehavior(login)])
  mediator.register(load, async () => result)

  const sent = await mediator.send(load, undefined)

  return { login, sent }
}

test('LoginBehavior_Unauthorized_StartsLoginAndSilencesTheError', async () => {
  // Act
  const { login, sent } = await send(unauthorized)

  // Assert
  expect(login.start).toHaveBeenCalled()
  expect(sent).toMatchObject({ ok: false, errors: [{ code: ErrorCodes.signingIn }] })
})

test('LoginBehavior_UnauthorizedWhenRedirectIsRefused_KeepsTheError', async () => {
  // Act
  const { sent } = await send(unauthorized, false)

  // Assert
  expect(sent).toBe(unauthorized)
})

test.each([success('done'), failure({ code: 'X', message: 'Broken', status: 500 })])(
  'LoginBehavior_OtherResult_DoesNothing',
  async (result) => {
    // Act
    const { login, sent } = await send(result)

    // Assert
    expect(login.start).not.toHaveBeenCalled()
    expect(sent).toBe(result)
  },
)
