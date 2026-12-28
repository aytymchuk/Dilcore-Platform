import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import { render } from 'vitest-browser-react'

import { LoadingState } from './LoadingState'

const wakingUp = 'The server is waking up. This can take a minute.'

beforeEach(() => void vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] }))
afterEach(() => void vi.useRealTimers())

test('LoadingState_AtFirst_ShowsNoExplanation', async () => {
  // Act
  const screen = await render(<LoadingState onCancel={() => {}} />)

  // Assert
  expect(screen.getByText(wakingUp).query()).toBeNull()
  expect(screen.getByRole('button', { name: 'Cancel' }).query()).toBeNull()
})

test('LoadingState_AfterFourSeconds_ExplainsTheWaitAndOffersCancel', async () => {
  // Arrange
  const onCancel = vi.fn()
  const screen = await render(<LoadingState onCancel={onCancel} />)

  // Act
  await vi.advanceTimersByTimeAsync(4000)
  await expect.element(screen.getByText(wakingUp)).toBeVisible()
  await screen.getByRole('button', { name: 'Cancel' }).click()

  // Assert
  expect(onCancel).toHaveBeenCalled()
})

test('LoadingState_SlowWithoutACancelAction_OffersNone', async () => {
  // Arrange
  const screen = await render(<LoadingState />)

  // Act
  await vi.advanceTimersByTimeAsync(4000)

  // Assert
  await expect.element(screen.getByText(wakingUp)).toBeVisible()
  expect(screen.getByRole('button').query()).toBeNull()
})
