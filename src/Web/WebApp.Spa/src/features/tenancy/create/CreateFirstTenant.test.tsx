import { useEffect, useState } from 'react'
import { afterEach, expect, test, vi } from 'vitest'
import { page } from 'vitest/browser'

import { ScreenLoading } from '@/shared/loading/ScreenLoading'
import '@/shared/styles/global.css'
import { renderSlice, tenantBody } from '@/shared/testing/tenancy'

import { CreateFirstTenant, registerCreateTenant } from '.'

afterEach(() => void vi.restoreAllMocks())

const intro =
  'A workspace keeps your data, pages and team in one place. Name it after your company or project.'
const created = () => Response.json(tenantBody('Acme Corp', 'acme-corp'), { status: 201 })
const never = () => new Promise<Response>(() => {})

async function renderStep(respond: () => Response | Promise<Response> = created) {
  const onCreated = vi.fn()
  const onSettled = vi.fn()
  const rendered = await renderSlice(
    <CreateFirstTenant onCreated={onCreated} onSettled={onSettled} />,
    registerCreateTenant,
    respond,
  )
  const { screen } = rendered
  const name = screen.getByLabelText('Name')
  const description = screen.getByLabelText('Description')
  const submit = () => screen.getByRole('button', { name: 'Create workspace' }).click()

  return { ...rendered, onCreated, onSettled, name, description, submit }
}

test('CreateFirstTenant_Shown_HasTheFormWithoutAPopup', async () => {
  // Act
  const step = await renderStep()

  // Assert
  const title = step.screen.getByRole('heading', { name: 'Create your first workspace' })
  await expect.element(title).toBeVisible()
  await expect
    .element(step.screen.getByRole('form', { name: 'Create your first workspace' }))
    .toHaveAccessibleDescription(intro)
  await expect.element(step.name).toHaveAttribute('placeholder', 'Olive & Oak')
  await expect
    .element(step.description)
    .toHaveAccessibleDescription('Optional. Say what this workspace is for.')
  expect(step.screen.getByRole('dialog').query()).toBeNull()
  expect(step.screen.getByRole('button', { name: 'Cancel' }).query()).toBeNull()
})

test('CreateFirstTenant_ValidInput_CreatesConfirmsAndHandsOverTheWorkspace', async () => {
  // Arrange
  const step = await renderStep()
  await step.name.fill(' Acme Corp ')

  // Act
  await step.submit()

  // Assert
  await expect.poll(() => step.onCreated.mock.calls).toEqual([['acme-corp']])
  expect(step.notifier.success).toHaveBeenCalledWith('Workspace created', 'Acme Corp is ready.')
  expect(step.onSettled).toHaveBeenCalled()
})

test('CreateFirstTenant_InvalidInput_ShowsTheSameMessagesAsThePopup', async () => {
  // Arrange
  const step = await renderStep()

  // Act
  await step.submit()

  // Assert
  await expect.element(step.name).toHaveAccessibleDescription('Name is required.')
  expect(step.fetch).not.toHaveBeenCalled()
})

test('CreateFirstTenant_CancelledAfterFourSeconds_KeepsWhatWasTyped', async () => {
  // Arrange
  vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout', 'Date'] })
  const step = await renderStep(never)
  await step.name.fill('Acme')
  await step.submit()
  await expect.element(step.name).toBeDisabled()
  await vi.advanceTimersByTimeAsync(4000)

  // Act
  await step.screen.getByRole('button', { name: 'Cancel' }).click()
  await vi.advanceTimersByTimeAsync(500)
  vi.useRealTimers()

  // Assert
  await expect.element(step.name).toBeEnabled()
  await expect.element(step.name).toHaveValue('Acme')
  expect(step.fetch.mock.calls[0]?.[1]?.signal?.aborted).toBe(true)
  expect(step.notifier.error).toHaveBeenCalledWith(expect.stringMatching(/may still have been/))
})

test('CreateFirstTenant_WithAMouse_StartsInTheName', async () => {
  // Act
  const step = await renderStep()

  // Assert
  await expect.element(step.name).toHaveFocus()
})

// The page arrives while the full-screen loader still covers it, as after a fast answer.
const stage = { showPage: () => {}, uncover: () => {} }

function CoveredStep() {
  const [isCovered, setCovered] = useState(true)
  const [isArrived, setArrived] = useState(false)
  useEffect(() => {
    stage.showPage = () => setArrived(true)
    stage.uncover = () => setCovered(false)
  }, [])

  return (
    <>
      {isCovered && <ScreenLoading />}
      {isArrived && <CreateFirstTenant onCreated={vi.fn()} onSettled={vi.fn()} />}
    </>
  )
}

test('CreateFirstTenant_ArrivingUnderTheLoader_StartsInTheNameOnceUncovered', async () => {
  // Arrange
  const { screen } = await renderSlice(<CoveredStep />, registerCreateTenant, created)
  await expect.element(screen.getByText('Loading', { exact: true })).toBeInTheDocument()
  stage.showPage()
  await expect.element(screen.getByLabelText('Name')).toBeInTheDocument()

  // Act
  stage.uncover()

  // Assert
  await expect.element(screen.getByLabelText('Name')).toHaveFocus()
})

test('CreateFirstTenant_OnATouchScreen_LeavesTheKeyboardClosed', async () => {
  // Arrange
  vi.spyOn(window, 'matchMedia').mockReturnValue({ matches: false } as MediaQueryList)

  // Act
  const step = await renderStep()

  // Assert
  await expect.element(step.name).toBeVisible()
  expect(document.activeElement).toBe(document.body)
  expect(window.matchMedia).toHaveBeenCalledWith('(pointer: fine)')
})

test.each([
  [390, 44],
  [1280, 36],
])('CreateFirstTenant_At%ipx_HasControls%ipxHigh', async (width, height) => {
  // Arrange
  await page.viewport(width, 800)

  // Act
  const step = await renderStep()
  const button = step.screen.getByRole('button', { name: 'Create workspace' })

  // Assert
  await expect.element(button).toBeVisible()
  expect(step.name.element().getBoundingClientRect().height).toBe(height)
  expect(button.element().getBoundingClientRect().height).toBe(height)
})
