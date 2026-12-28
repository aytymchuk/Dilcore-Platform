import { expect, test, vi } from 'vitest'

import { ErrorCodes, failure, type Result, success } from '@/shared/result/result'

import { Mediator } from './mediator'
import { defineCommand, defineQuery } from './requestType'
import { retryBehavior } from './retryBehavior'

const load = defineQuery<void, string>('test/load')
const save = defineCommand<void, string>('test/save')
const asleep = failure({ code: 'X', message: 'Asleep', status: 503 })

function setup(results: Result<string>[], attemptMs = 0) {
  let clock = 0
  const handler = vi.fn(async () => {
    clock += attemptMs
    return results.length > 1 ? results.shift()! : results[0]
  })
  const wait = vi.fn(async (ms: number) => void (clock += ms))
  const mediator = new Mediator([retryBehavior({ wait, now: () => clock })])
  mediator.register(load, handler)
  mediator.register(save, handler)

  return { mediator, handler, wait }
}

const delays = (wait: ReturnType<typeof setup>['wait']) => wait.mock.calls.map(([ms]) => ms)

test.each([
  ['BadGateway', failure({ code: 'X', message: 'x', status: 502 })],
  ['Unavailable', asleep],
  ['GatewayTimeout', failure({ code: 'X', message: 'x', status: 504 })],
  ['RequestTimeout', failure({ code: 'X', message: 'x', status: 408 })],
  ['NoNetwork', failure({ code: ErrorCodes.network, message: 'x' })],
  ['NoAnswerInTime', failure({ code: ErrorCodes.timeout, message: 'x' })],
])('Retry_QueryWith%s_TriesAgainAndReturnsTheAnswer', async (_, failed) => {
  // Arrange
  const { mediator, handler } = setup([failed, success('done')])

  // Act
  const result = await mediator.send(load, undefined)

  // Assert
  expect(result).toEqual(success('done'))
  expect(handler).toHaveBeenCalledTimes(2)
})

test.each([400, 401, 403, 404, 409, 500])('Retry_QueryWithStatus%i_TriesOnce', async (status) => {
  // Arrange
  const { mediator, handler } = setup([failure({ code: 'X', message: 'x', status })])

  // Act
  await mediator.send(load, undefined)

  // Assert
  expect(handler).toHaveBeenCalledTimes(1)
})

test('Retry_Command_IsNeverRepeated', async () => {
  // Arrange
  const { mediator, handler } = setup([asleep])

  // Act
  const result = await mediator.send(save, undefined)

  // Assert
  expect(result).toBe(asleep)
  expect(handler).toHaveBeenCalledTimes(1)
})

test('Retry_ServerThatStaysAsleep_BacksOffAndGivesUp', async () => {
  // Arrange
  const { mediator, wait } = setup([asleep])

  // Act
  const result = await mediator.send(load, undefined)

  // Assert
  expect(result).toBe(asleep)
  expect(delays(wait).slice(0, 5)).toEqual([1000, 2000, 4000, 8000, 8000])
  expect(delays(wait).reduce((sum, ms) => sum + ms)).toBeLessThanOrEqual(150_000)
})

test('Retry_AttemptThatUsedUpTheTime_IsNotRepeated', async () => {
  // Arrange
  const { mediator, handler } = setup([asleep], 150_000)

  // Act
  await mediator.send(load, undefined)

  // Assert
  expect(handler).toHaveBeenCalledTimes(1)
})

test('Retry_WaitThatOutlastedTheTime_StartsNoNewAttempt', async () => {
  // Arrange
  let clock = 0
  const handler = vi.fn(async () => asleep)
  // A browser may hold back the timers of a tab in the background.
  const wait = async () => void (clock += 200_000)
  const mediator = new Mediator([retryBehavior({ wait, now: () => clock })])
  mediator.register(load, handler)

  // Act
  const result = await mediator.send(load, undefined)

  // Assert
  expect(result).toBe(asleep)
  expect(handler).toHaveBeenCalledTimes(1)
})

test('Retry_CancelledWhileWaiting_StopsAtOnce', async () => {
  // Arrange
  const controller = new AbortController()
  const handler = vi.fn(async () => asleep)
  const mediator = new Mediator([retryBehavior()])
  mediator.register(load, handler)

  // Act
  const pending = mediator.send(load, undefined, controller.signal)
  await vi.waitFor(() => expect(handler).toHaveBeenCalled())
  controller.abort()
  const result = await pending

  // Assert
  expect(result).toMatchObject({ errors: [{ code: ErrorCodes.cancelled }] })
  expect(handler).toHaveBeenCalledTimes(1)
})
