import { expect, test, vi } from 'vitest'

import { ErrorCodes, failure, success } from '@/shared/result/result'

import { errorToastBehavior } from './errorToastBehavior'
import { Mediator } from './mediator'
import { defineCommand, defineQuery, type RequestType } from './requestType'

const load = defineQuery<void, string>('test/load')
const save = defineCommand<void, string>('test/save')
const submit = defineCommand<void, string>('test/submit', { showsFieldErrors: true })

async function sendThroughToasts(
  result: ReturnType<typeof failure> | ReturnType<typeof success>,
  type: RequestType<void, string> = save,
) {
  const notifier = { error: vi.fn() }
  const mediator = new Mediator([errorToastBehavior(notifier)])
  mediator.register(type, async () => result as never)

  const sent = await mediator.send(type, undefined)

  return { notifier, sent }
}

test('ErrorToast_FailedCommand_ShowsEachErrorOnceAndReturnsIt', async () => {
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

const invalid = failure({ code: 'V', message: 'Invalid', fieldErrors: { name: ['Required'] } })

test('ErrorToast_FailedQuery_LeavesTheErrorToThePage', async () => {
  // Act
  const { notifier } = await sendThroughToasts(failure({ code: 'A', message: 'First' }), load)

  // Assert
  expect(notifier.error).not.toHaveBeenCalled()
})

test.each([
  ['FormThatShowsThem', submit, 0],
  ['OtherCommand', save, 1],
])('ErrorToast_FieldErrorsFor%s_Toasts%#', async (_, type, toasts) => {
  // Act
  const { notifier } = await sendThroughToasts(invalid, type)

  // Assert
  expect(notifier.error).toHaveBeenCalledTimes(toasts)
})
