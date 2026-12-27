import { expect, test, vi } from 'vitest'

import { ErrorCodes, failure, success } from '@/shared/result/result'

import { errorToastBehavior } from './errorToastBehavior'
import { Mediator } from './mediator'
import { defineQuery } from './requestType'

const load = defineQuery<void, string>('test/load')

async function sendThroughToasts(result: ReturnType<typeof failure> | ReturnType<typeof success>) {
  const notifier = { error: vi.fn() }
  const mediator = new Mediator([errorToastBehavior(notifier)])
  mediator.register(load, async () => result as never)

  const sent = await mediator.send(load, undefined)

  return { notifier, sent }
}

test('ErrorToast_FailedResult_ShowsEachErrorOnceAndReturnsIt', async () => {
  // Arrange
  const failed = failure({ code: 'A', message: 'First' }, { code: 'B', message: 'Second' })

  // Act
  const { notifier, sent } = await sendThroughToasts(failed)

  // Assert
  expect(notifier.error.mock.calls).toEqual([['First'], ['Second']])
  expect(sent).toBe(failed)
})

test('ErrorToast_SuccessfulResult_ShowsNothing', async () => {
  // Act
  const { notifier } = await sendThroughToasts(success('done'))

  // Assert
  expect(notifier.error).not.toHaveBeenCalled()
})

test('ErrorToast_CancelledRequest_ShowsNothing', async () => {
  // Arrange
  const cancelled = failure({ code: ErrorCodes.cancelled, message: 'Cancelled' })

  // Act
  const { notifier } = await sendThroughToasts(cancelled)

  // Assert
  expect(notifier.error).not.toHaveBeenCalled()
})
