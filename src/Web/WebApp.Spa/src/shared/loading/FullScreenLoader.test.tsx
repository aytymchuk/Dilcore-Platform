import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import { commands } from 'vitest/browser'
import { render } from 'vitest-browser-react'

import '@/shared/styles/global.css'

import { LoaderProvider } from './LoaderProvider'
import { ScreenLoading } from './ScreenLoading'

const wakingUp = 'The server is waking up. This can take a minute.'

beforeEach(() => void vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout', 'Date'] }))
afterEach(async () => {
  vi.useRealTimers()
  await commands.setReducedMotion('no-preference')
})

type Props = { isLoading?: boolean; title?: string; onCancel?: () => void }

function Screen({ isLoading = true, title, onCancel }: Props) {
  return (
    <LoaderProvider>
      {isLoading ? <ScreenLoading title={title} onCancel={onCancel} /> : <p>Ready</p>}
    </LoaderProvider>
  )
}

const loader = () => document.querySelector('[data-slot="full-screen-loader"]')
const wait = (ms: number) => vi.advanceTimersByTimeAsync(ms)

// Waits for React to draw what the timers asked for.
async function movingLine() {
  await expect.poll(loader).not.toBeNull()

  return document.querySelector('[data-slot="loader-line"]')!
}

test('FullScreenLoader_LoadingUnder200Milliseconds_IsNeverShown', async () => {
  // Arrange
  const screen = await render(<Screen />)
  await wait(199)

  // Act
  await screen.rerender(<Screen isLoading={false} />)
  await wait(1000)

  // Assert
  expect(loader()).toBeNull()
  await expect.element(screen.getByText('Ready')).toBeVisible()
})

test('FullScreenLoader_LoadingLongerThan200Milliseconds_ShowsTheProductName', async () => {
  // Arrange
  const screen = await render(<Screen />)

  // Act
  await wait(200)

  // Assert
  await expect.element(screen.getByText('Dilcore')).toBeVisible()
  expect(screen.getByRole('status').element().textContent).toContain('Loading')
})

test('FullScreenLoader_WithATitle_ShowsItInsteadOfTheProductName', async () => {
  // Arrange
  const screen = await render(<Screen title="Acme Corp" />)

  // Act
  await wait(200)

  // Assert
  await expect.element(screen.getByText('Acme Corp')).toBeVisible()
  expect(screen.getByText('Dilcore').query()).toBeNull()
})

test('FullScreenLoader_LoadedJustAfterItAppeared_StaysFor400Milliseconds', async () => {
  // Arrange
  const screen = await render(<Screen title="Acme Corp" />)
  await wait(200)

  // Act
  await screen.rerender(<Screen isLoading={false} />)
  await wait(399)

  // Assert
  expect(loader()).not.toBeNull()
  expect(screen.getByText('Ready').element().closest('[inert]')).not.toBeNull()
  expect(screen.getByText('Acme Corp').query()).not.toBeNull()
  await wait(1)
  await expect.poll(loader).toBeNull()
  expect(screen.getByText('Ready').element().closest('[inert]')).toBeNull()
})

test('FullScreenLoader_AfterFourSecondsOfLoading_ExplainsTheWaitAndOffersCancel', async () => {
  // Arrange
  const onCancel = vi.fn()
  const screen = await render(<Screen onCancel={onCancel} />)
  await wait(3999)
  expect(screen.getByText(wakingUp).query()).toBeNull()

  // Act
  await wait(1)
  await screen.getByRole('button', { name: 'Cancel' }).click()

  // Assert
  await expect.element(screen.getByText(wakingUp)).toBeVisible()
  expect(onCancel).toHaveBeenCalled()
})

test('FullScreenLoader_SeveralRequestsInARow_StaysOneLoaderAndCountsFromTheFirst', async () => {
  // Arrange
  const Steps = ({ step }: { step: string }) => (
    <LoaderProvider>
      <ScreenLoading key={step} />
    </LoaderProvider>
  )
  const screen = await render(<Steps step="session" />)
  await wait(3000)
  await expect.poll(loader).not.toBeNull()
  const first = loader()

  // Act
  await screen.rerender(<Steps step="profile" />)
  await wait(1000)

  // Assert
  expect(loader()).toBe(first)
  await expect.element(screen.getByText(wakingUp)).toBeVisible()
})

test('FullScreenLoader_WithoutReducedMotion_MovesTheLine', async () => {
  // Arrange
  await render(<Screen />)

  // Act
  await wait(200)

  // Assert
  const line = await movingLine()
  expect(getComputedStyle(line).animationName).toBe('loader-line')
})

test('FullScreenLoader_WithReducedMotion_KeepsTheLineStillAndSaysWhatHappens', async () => {
  // Arrange
  await commands.setReducedMotion('reduce')
  const screen = await render(<Screen />)

  // Act
  await wait(200)

  // Assert
  const line = await movingLine()
  expect(getComputedStyle(line).animationName).toBe('none')
  await expect.element(screen.getByText('Loading…')).toBeVisible()
})

test('FullScreenLoader_WhenTheWaitIsExplained_KeepsTheNameAndTheLineInPlace', async () => {
  // Arrange
  await render(<Screen onCancel={() => {}} />)
  await wait(200)
  const line = await movingLine()
  const top = line.parentElement!.getBoundingClientRect().top

  // Act
  await wait(3800)
  await expect.poll(() => loader()?.textContent).toContain(wakingUp)

  // Assert
  expect(line.parentElement!.getBoundingClientRect().top).toBe(top)
})
