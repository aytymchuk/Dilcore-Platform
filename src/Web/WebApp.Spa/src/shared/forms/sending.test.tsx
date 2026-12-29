import { afterEach, expect, test, vi } from 'vitest'
import { commands, userEvent } from 'vitest/browser'

import '@/shared/styles/global.css'
import { errorToastBehavior } from '@/shared/mediator/errorToastBehavior'
import { Mediator } from '@/shared/mediator/mediator'
import { defineCommand } from '@/shared/mediator/requestType'
import { type Result, success } from '@/shared/result/result'
import { renderWithServices, testServices } from '@/shared/testing/services'
import { Input } from '@/shared/ui/input'

import { CancelButton } from './CancelButton'
import { LoadingButton } from './LoadingButton'
import { LockableForm } from './LockableForm'
import { useSendCommand } from './useSendCommand'

const save = defineCommand<string, string>('test/save')
const mayBeSaved = 'Your change may still have been saved. Check before trying again.'

afterEach(async () => {
  vi.useRealTimers()
  await commands.setReducedMotion('no-preference')
})

type Outside = { onSuccess: () => void }

function Form({ onSuccess }: Outside) {
  const command = useSendCommand(save, { successMessage: 'Saved.', onSuccess })

  return (
    <LockableForm
      title="Edit the name"
      intro="Others see it."
      isLocked={command.isSending}
      isSlow={command.canCancel}
      onSubmit={(event) => {
        event.preventDefault()
        command.send('Ada')
      }}
      actions={
        <>
          {command.canCancel && <CancelButton onClick={command.cancel} />}
          <LoadingButton type="submit" isLoading={command.isSending} loadingLabel="Saving…">
            Save
          </LoadingButton>
        </>
      }
    >
      <Input aria-label="Name" defaultValue="Ada" />
      <button type="button">Inside</button>
    </LockableForm>
  )
}

function Delete() {
  const command = useSendCommand(save, { successMessage: 'Deleted.' })

  return (
    <LoadingButton
      isLoading={command.isSending}
      loadingLabel="Deleting…"
      onClick={() => command.send('it')}
    >
      Delete
    </LoadingButton>
  )
}

async function renderForm(
  answer: (signal?: AbortSignal) => Promise<Result<string>>,
  ui?: 'button',
) {
  const handler = vi.fn((_: string, signal?: AbortSignal) => answer(signal))
  const notifier = { error: vi.fn(), success: vi.fn() }
  const onSuccess = vi.fn()
  const mediator = new Mediator([errorToastBehavior(notifier)])
  mediator.register(save, handler)
  const element = ui ? <Delete /> : <Form onSuccess={onSuccess} />
  const screen = await renderWithServices(element, testServices({ mediator, notifier }))

  return { screen, handler, notifier, onSuccess }
}

const never = () => new Promise<Result<string>>(() => {})

function held() {
  let resolve: (result: Result<string>) => void = () => {}
  const promise = new Promise<Result<string>>((done) => void (resolve = done))

  return { answer: () => promise, resolve: (result: Result<string>) => resolve(result) }
}

test('Sending_InFlight_SpinsLocksTheFormAndAnnouncesIt', async () => {
  // Arrange
  const { screen } = await renderForm(never)
  const button = screen.getByRole('button', { name: 'Save' })
  await document.fonts.ready
  const width = button.element().getBoundingClientRect().width

  // Act
  await button.click()

  // Assert
  const busy = screen.getByRole('button', { name: 'Saving…' })
  await expect.element(busy).toHaveAttribute('aria-disabled', 'true')
  expect(busy.element().getBoundingClientRect().width).toBe(width)
  await expect.element(screen.getByLabelText('Name')).toBeDisabled()
  await expect.element(screen.getByRole('button', { name: 'Inside' })).toBeDisabled()
  await expect
    .element(screen.getByRole('status').filter({ hasText: 'Saving…' }))
    .toBeInTheDocument()
  expect(busy.element().querySelector('[data-slot="spinner"]')).not.toBeNull()
})

test('Sending_ClickedTwiceAndEntered_SendsOnce', async () => {
  // Arrange
  const { screen, handler } = await renderForm(never)
  await screen.getByRole('button', { name: 'Save' }).click()

  // Act
  await screen.getByRole('button', { name: 'Saving…' }).click({ force: true })
  await userEvent.keyboard('{Enter}')

  // Assert
  expect(handler).toHaveBeenCalledTimes(1)
})

test('Sending_Succeeded_ConfirmsUnlocksAndReturnsTheFocus', async () => {
  // Arrange
  const request = held()
  const { screen, notifier, onSuccess } = await renderForm(request.answer)
  await screen.getByLabelText('Name').click()
  await userEvent.keyboard('{Enter}')
  const busy = screen.getByRole('button', { name: 'Saving…' })
  await expect.element(busy).toHaveFocus()

  // Act
  request.resolve(success('done'))

  // Assert
  await expect.element(screen.getByLabelText('Name')).toHaveFocus()
  expect(notifier.success).toHaveBeenCalledWith('Saved.', undefined)
  expect(onSuccess).toHaveBeenCalled()
})

test('Sending_Failed_ShowsAToastAndUnlocks', async () => {
  // Arrange
  const failed = { ok: false as const, errors: [{ code: 'CONFLICT', message: 'Taken.' }] }
  const { screen, notifier, onSuccess } = await renderForm(async () => failed)

  // Act
  await screen.getByRole('button', { name: 'Save' }).click()

  // Assert
  await expect.poll(() => notifier.error.mock.calls).toEqual([['Taken.']])
  await expect.element(screen.getByLabelText('Name')).toBeEnabled()
  expect(notifier.success).not.toHaveBeenCalled()
  expect(onSuccess).not.toHaveBeenCalled()
})

test('Sending_ForFourSeconds_OffersCancelWhichStopsWaiting', async () => {
  // Arrange
  vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout', 'Date'] })
  const { screen, handler, notifier } = await renderForm(never)
  await screen.getByRole('button', { name: 'Save' }).click()
  await vi.advanceTimersByTimeAsync(3000)
  expect(screen.getByRole('button', { name: 'Cancel' }).query()).toBeNull()
  await vi.advanceTimersByTimeAsync(1000)

  const note = 'If you cancel, the change may still be saved.'
  await expect.element(screen.getByText(note, { exact: false })).toBeVisible()

  // Act
  await screen.getByRole('button', { name: 'Cancel' }).click()
  // TanStack Query tells its observers on a timer.
  await vi.advanceTimersByTimeAsync(0)

  // Assert
  await expect.element(screen.getByLabelText('Name')).toBeEnabled()
  await expect.element(screen.getByRole('button', { name: 'Save' })).toBeVisible()
  expect(handler.mock.calls[0]?.[1]?.aborted).toBe(true)
  expect(notifier.error).toHaveBeenCalledWith(mayBeSaved)
})

test('Sending_AButtonOutsideAForm_FollowsTheSameRules', async () => {
  // Arrange
  const request = held()
  const { screen, handler, notifier } = await renderForm(request.answer, 'button')
  await screen.getByRole('button', { name: 'Delete' }).click()
  const busy = screen.getByRole('button', { name: 'Deleting…' })
  await busy.click({ force: true })

  // Act
  request.resolve(success('done'))

  // Assert
  await expect.element(screen.getByRole('button', { name: 'Delete' })).toBeVisible()
  expect(handler).toHaveBeenCalledTimes(1)
  expect(notifier.success).toHaveBeenCalledWith('Deleted.', undefined)
})

test.each([
  ['no-preference', 'spin'],
  ['reduce', 'none'],
] as const)('Spinner_WithMotion%s_Animates%s', async (motion, animation) => {
  // Arrange
  await commands.setReducedMotion(motion)
  const { screen } = await renderForm(never)

  // Act
  await screen.getByRole('button', { name: 'Save' }).click()

  // Assert
  const busy = screen.getByRole('button', { name: 'Saving…' })
  const spinner = busy.element().querySelector('[data-slot="spinner"]')!
  expect(getComputedStyle(spinner).animationName).toBe(animation)
})
