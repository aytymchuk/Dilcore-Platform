import { expect, test, vi } from 'vitest'

import { ErrorCodes, failure, success } from '@/shared/result/result'

import { errorToastBehavior } from './errorToastBehavior'
import { Mediator } from './mediator'
import { defineCommand, defineQuery, type RequestType } from './requestType'

const load = defineQuery<void, string>('test/load')
const save = defineCommand<void, string>('test/save')
const create = defineCommand<void, string>('test/create', { failureTitle: 'Not created' })
const submit = defineCommand<void, string>('test/submit', { showsFieldErrors: true })

async function sendThroughToasts(
  result: ReturnType<typeof failure> | ReturnType<typeof success>,
  type: RequestType<void, string> = save,
) {
  const notifier = { error: vi.fn(), success: vi.fn() }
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

const unsure = 'Your change may still have been saved. Check before trying again.'

test.each([
  ['ClientTimeout', { code: ErrorCodes.timeout }],
  ['RequestTimeout', { code: 'X', status: 408 }],
  ['GatewayTimeout', { code: 'X', status: 504 }],
  ['BadGateway', { code: 'X', status: 502 }],
  ['LostConnection', { code: ErrorCodes.network }],
])('ErrorToast_CommandWith%s_WarnsThatItMayHaveBeenDone', async (_, error) => {
  // Act
  const { notifier } = await sendThroughToasts(failure({ ...error, message: 'Failed.' }))

  // Assert
  expect(notifier.error).toHaveBeenCalledWith('Failed.', unsure)
})

test('ErrorToast_CommandThatWasRefused_AddsNoWarning', async () => {
  // Act
  const { notifier } = await sendThroughToasts(
    failure({ code: 'X', message: 'Failed.', status: 503 }),
  )

  // Assert
  expect(notifier.error).toHaveBeenCalledWith('Failed.')
})

test('ErrorToast_RefusedCommand_SaysAccessDenied', async () => {
  // Arrange
  const refused = failure({ code: 'FORBIDDEN', message: 'The request failed.', status: 403 })

  // Act
  const { notifier } = await sendThroughToasts(refused)

  // Assert
  expect(notifier.error.mock.calls).toEqual([['Access denied']])
})

test('ErrorToast_CommandWithAFailureTitle_ShowsTheMessageBelowIt', async () => {
  // Act
  const { notifier } = await sendThroughToasts(failure({ code: 'A', message: 'Taken.' }), create)

  // Assert
  expect(notifier.error.mock.calls).toEqual([['Not created', 'Taken.']])
})

test('ErrorToast_UnknownOutcomeWithAFailureTitle_DoesNotClaimItFailed', async () => {
  // Arrange
  const lost = failure({ code: ErrorCodes.network, message: 'Failed.' })

  // Act
  const { notifier } = await sendThroughToasts(lost, create)

  // Assert
  expect(notifier.error.mock.calls).toEqual([['Failed.', unsure]])
})

test('ErrorToast_FailureThatTheFormShows_ShowsNoToast', async () => {
  // Arrange
  const explained = defineCommand<void, string>('test/explained', {
    isShownByForm: ({ status }) => status === 409,
  })
  const failed = failure(
    { code: 'CONFLICT', message: 'Outdated', status: 409 },
    { code: 'A', message: 'Something else', status: 400 },
  )

  // Act
  const { notifier } = await sendThroughToasts(failed, explained)

  // Assert
  expect(notifier.error.mock.calls).toEqual([['Something else']])
})
