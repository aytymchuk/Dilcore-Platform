import { expect, test } from 'vitest'

import { useRequestQuery } from '@/shared/data/useRequest'
import { Mediator } from '@/shared/mediator/mediator'
import { defineQuery } from '@/shared/mediator/requestType'
import { failure, type Result, success } from '@/shared/result/result'
import { renderWithServices, testServices } from '@/shared/testing/services'

import { QueryState } from './QueryState'

const orders = defineQuery<void, string>('test/orders')
const totals = defineQuery<void, string>('test/totals')
const list = defineQuery<void, string[]>('test/list')

const isEmpty = (items: string[]) => items.length === 0

const refused = () => failure({ code: 'FORBIDDEN', message: 'Forbidden.', status: 403 })

function Part({ type }: { type: typeof orders }) {
  const query = useRequestQuery(type, undefined)

  return (
    <>
      <button onClick={() => void query.refetch()}>Reload {type.name}</button>
      <QueryState query={query}>{(text) => <p>{text}</p>}</QueryState>
    </>
  )
}

function renderParts(answerOrders: () => Result<string>) {
  const mediator = new Mediator()
  mediator.register(orders, async () => answerOrders())
  mediator.register(totals, async () => success('12 in total'))
  const parts = (
    <>
      <Part type={orders} />
      <Part type={totals} />
    </>
  )

  return renderWithServices(parts, testServices({ mediator }))
}

test('QueryState_RefusedComponent_SaysAccessDeniedInItsPlace', async () => {
  // Act
  const screen = await renderParts(refused)

  // Assert: the message is announced, has no button and leaves the other component alone
  const message = screen.getByRole('alert')
  await expect.element(message.getByRole('heading', { name: 'Access denied' })).toBeVisible()
  const advice = message.getByText('You do not have permission for this. Ask a workspace owner.')
  await expect.element(advice).toBeVisible()
  expect(message.getByRole('button').query()).toBeNull()
  await expect.element(screen.getByText('12 in total')).toBeVisible()
})

test('QueryState_RefusedOnReload_HidesTheDataLoadedBefore', async () => {
  // Arrange
  let isAllowed = true
  const screen = await renderParts(() => (isAllowed ? success('3 orders') : refused()))
  await expect.element(screen.getByText('3 orders')).toBeVisible()
  isAllowed = false

  // Act
  await screen.getByRole('button', { name: 'Reload test/orders' }).click()

  // Assert
  await expect.element(screen.getByRole('heading', { name: 'Access denied' })).toBeVisible()
  expect(screen.getByText('3 orders').query()).toBeNull()
})

function List({ staleTime = 0 }) {
  const query = useRequestQuery(list, undefined, { staleTime })

  return (
    <QueryState query={query} empty={{ when: isEmpty, show: <p>First step</p> }}>
      {(items) => <p>{items.join()}</p>}
    </QueryState>
  )
}

function listServices(answer: () => Promise<Result<string[]>>) {
  const mediator = new Mediator()
  mediator.register(list, answer)

  return testServices({ mediator })
}

test.each([
  [[], 'First step'],
  [['Order'], 'Order'],
])('QueryState_List%j_Shows%s', async (items, shown) => {
  // Act
  const screen = await renderWithServices(
    <List />,
    listServices(async () => success(items)),
  )

  // Assert
  await expect.element(screen.getByText(shown)).toBeVisible()
})

test('QueryState_FailedList_ShowsTheErrorAndNoFirstStep', async () => {
  // Arrange
  const failed = () => failure({ code: 'UNEXPECTED', message: 'It broke.', status: 500 })

  // Act
  const screen = await renderWithServices(
    <List />,
    listServices(async () => failed()),
  )

  // Assert
  await expect.element(screen.getByText('It broke.')).toBeVisible()
  expect(screen.getByText('First step').query()).toBeNull()
})

test('QueryState_EmptyListFromBefore_WaitsForTheNewAnswer', async () => {
  // Arrange: what was kept says there is nothing, and the server now has one
  let answer: (result: Result<string[]>) => void = () => {}
  const asked = new Promise<Result<string[]>>((resolve) => (answer = resolve))
  const services = listServices(() => asked)
  services.queryClient.setQueryData([list.name, null, undefined], [])

  // Act
  const screen = await renderWithServices(<List />, services)

  // Assert
  await expect.element(screen.getByText('Loading', { exact: true })).toBeInTheDocument()
  expect(screen.getByText('First step').query()).toBeNull()
  answer(success(['Order']))
  await expect.element(screen.getByText('Order')).toBeVisible()
})

test('QueryState_EmptyListStillFresh_ShowsTheFirstStepAtOnce', async () => {
  // Arrange
  const services = listServices(async () => success([]))
  services.queryClient.setQueryData([list.name, null, undefined], [])

  // Act
  const screen = await renderWithServices(<List staleTime={60_000} />, services)

  // Assert
  await expect.element(screen.getByText('First step')).toBeVisible()
})
