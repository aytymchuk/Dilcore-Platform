import { expect, test, vi } from 'vitest'

import { errorToastBehavior } from '@/shared/mediator/errorToastBehavior'
import { Mediator } from '@/shared/mediator/mediator'
import { defineCommand, defineQuery } from '@/shared/mediator/requestType'
import { failure, success } from '@/shared/result/result'
import { QueryState } from '@/shared/states/QueryState'
import { renderWithServices, testServices } from '@/shared/testing/services'

import { useRequestCommand, useRequestQuery } from './useRequest'

const greet = defineQuery<string, string>('test/greet')
const rename = defineCommand<string, string>('test/rename')

function Greeting() {
  const query = useRequestQuery(greet, 'Ada')

  return <QueryState query={query}>{(greeting) => <p>{greeting}</p>}</QueryState>
}

function Rename() {
  const command = useRequestCommand(rename)

  return (
    <>
      <button onClick={() => command.mutate('Grace')}>Rename</button>
      <p>{command.data ?? command.error?.message}</p>
    </>
  )
}

test('RequestQuery_Pending_ShowsLoading', async () => {
  // Arrange
  const mediator = new Mediator()
  mediator.register(greet, () => new Promise(() => {}))

  // Act
  const screen = await renderWithServices(<Greeting />, testServices({ mediator }))

  // Assert
  await expect.element(screen.getByText('Loading', { exact: true })).toBeInTheDocument()
})

test('RequestQuery_FailureThenRetry_ShowsErrorThenValue', async () => {
  // Arrange
  const mediator = new Mediator()
  let attempts = 0
  mediator.register(greet, async (name) => {
    attempts += 1
    return attempts === 1 ? failure({ code: 'X', message: 'Not today' }) : success(`Hello ${name}`)
  })
  const screen = await renderWithServices(<Greeting />, testServices({ mediator }))
  await expect.element(screen.getByRole('alert')).toBeVisible()
  await expect.element(screen.getByText('Not today')).toBeVisible()

  // Act
  await screen.getByRole('button', { name: 'Try again' }).click()

  // Assert
  await expect.element(screen.getByText('Hello Ada')).toBeVisible()
})

test('RequestQuery_ThrowingHandler_ShowsGenericError', async () => {
  // Arrange
  const mediator = new Mediator()
  mediator.register(greet, async () => {
    throw new Error('secret detail')
  })

  // Act
  const screen = await renderWithServices(<Greeting />, testServices({ mediator }))

  // Assert
  await expect.element(screen.getByText('Something went wrong.')).toBeVisible()
})

test('RequestQuery_OtherTenant_IsCachedSeparately', async () => {
  // Arrange
  const mediator = new Mediator()
  mediator.register(greet, async () => success('Hello'))
  const services = testServices({ mediator, getTenant: () => 'acme' })

  // Act
  const screen = await renderWithServices(<Greeting />, services)

  // Assert
  await expect.element(screen.getByText('Hello')).toBeVisible()
  expect(services.queryClient.getQueryData(['test/greet', 'acme', 'Ada'])).toBe('Hello')
})

test.each([
  ['Success', success('Renamed'), 'Renamed'],
  ['Failure', failure({ code: 'X', message: 'Name taken' }), 'Name taken'],
])('RequestCommand_%s_ExposesOutcome', async (_, result, text) => {
  // Arrange
  const mediator = new Mediator()
  mediator.register(rename, async () => result)
  const screen = await renderWithServices(<Rename />, testServices({ mediator }))

  // Act
  await screen.getByRole('button', { name: 'Rename' }).click()

  // Assert
  await expect.element(screen.getByText(text, { exact: true })).toBeVisible()
})

test('RequestCommand_RefusedAction_ToastsAccessDeniedAndStaysInPlace', async () => {
  // Arrange
  const notifier = { error: vi.fn(), success: vi.fn() }
  const mediator = new Mediator([errorToastBehavior(notifier)])
  mediator.register(rename, async () => failure({ code: 'X', message: 'No.', status: 403 }))
  const screen = await renderWithServices(<Rename />, testServices({ mediator }))

  // Act
  await screen.getByRole('button', { name: 'Rename' }).click()

  // Assert
  await expect.poll(() => notifier.error.mock.calls).toEqual([['Access denied']])
  await expect.element(screen.getByRole('button', { name: 'Rename' })).toBeVisible()
})
