import { expect, test, vi } from 'vitest'

import { Mediator } from '@/shared/mediator/mediator'
import { defineCommand, defineQuery } from '@/shared/mediator/requestType'
import { ErrorCodes, failure, type Result, success } from '@/shared/result/result'
import { QueryState } from '@/shared/states/QueryState'
import { renderWithServices, testServices } from '@/shared/testing/services'

import { useRequestCommand, useRequestQuery } from './useRequest'

const greet = defineQuery<void, string>('test/greet')
const rename = defineCommand<void, string>('test/rename')

// Waits until the caller gives up, like a request to a server that is still waking up.
function untilCancelled(signal?: AbortSignal) {
  return new Promise<Result<string>>((resolve) => {
    const cancelled = failure({ code: ErrorCodes.cancelled, message: 'Cancelled' })
    signal?.addEventListener('abort', () => resolve(cancelled))
  })
}

function Greeting() {
  const query = useRequestQuery(greet, undefined)

  return (
    <>
      <button onClick={query.cancel}>Stop</button>
      <QueryState query={query}>{(greeting) => <p>{greeting}</p>}</QueryState>
    </>
  )
}

function Rename() {
  const command = useRequestCommand(rename)

  return (
    <>
      <button onClick={() => command.mutate()}>Rename</button>
      <button onClick={command.cancel}>Stop</button>
      <p>{command.status}</p>
    </>
  )
}

test('CancelQuery_ThenTryAgain_ShowsCancelledThenTheValue', async () => {
  // Arrange
  const mediator = new Mediator()
  const handler = vi.fn(async () => success('Hello'))
  handler.mockImplementationOnce(
    (...args: unknown[]) => untilCancelled(args[1] as AbortSignal) as never,
  )
  mediator.register(greet, handler)
  const screen = await renderWithServices(<Greeting />, testServices({ mediator }))

  // Act
  await screen.getByRole('button', { name: 'Stop' }).click()
  await expect.element(screen.getByText('You cancelled this request.')).toBeVisible()
  await screen.getByRole('button', { name: 'Try again' }).click()

  // Assert
  await expect.element(screen.getByText('Hello')).toBeVisible()
})

test('CancelCommand_WhileRunning_ResetsItAndRefreshesTheData', async () => {
  // Arrange
  const mediator = new Mediator()
  const handler = vi.fn((_: void, signal?: AbortSignal) => untilCancelled(signal))
  mediator.register(rename, handler)
  const services = testServices({ mediator })
  const refresh = vi.spyOn(services.queryClient, 'invalidateQueries')
  const screen = await renderWithServices(<Rename />, services)
  await screen.getByRole('button', { name: 'Rename' }).click()
  await expect.element(screen.getByText('pending')).toBeVisible()

  // Act
  await screen.getByRole('button', { name: 'Stop' }).click()

  // Assert
  await expect.element(screen.getByText('idle')).toBeVisible()
  await expect.poll(() => refresh.mock.calls.length).toBe(1)
  expect(handler.mock.calls[0][1]!.aborted).toBe(true)
})
