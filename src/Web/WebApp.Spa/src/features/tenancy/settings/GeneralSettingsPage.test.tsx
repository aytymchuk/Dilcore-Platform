import { createMemoryRouter, Link } from 'react-router'
import { RouterProvider } from 'react-router/dom'
import { expect, test, vi } from 'vitest'
import { page } from 'vitest/browser'

import '@/shared/styles/global.css'
import { createApiClient } from '@/shared/http/apiClient'
import { errorToastBehavior } from '@/shared/mediator/errorToastBehavior'
import { Mediator } from '@/shared/mediator/mediator'
import { renderWithServices, testServices } from '@/shared/testing/services'

import { GeneralSettingsPage, registerWorkspaceSettings } from '.'

const workspace = {
  name: 'Olive & Oak',
  systemName: 'olive-oak',
  description: 'Orders and deliveries.',
  eTag: '6917529027641081857',
}
const theirs = { ...workspace, name: 'Olive Theirs', description: 'Their words.', eTag: '2' }
const outdated = () => Response.json({ errorCode: 'CONFLICT' }, { status: 409 })

type Server = {
  get?: () => Response | Promise<Response>
  put?: (body: Record<string, string>) => Response | Promise<Response>
}

const saving = (body: Record<string, string>) => Response.json({ ...workspace, ...body, eTag: '7' })

async function open({ get = () => Response.json(workspace), put = saving }: Server = {}) {
  const sent: Record<string, string>[] = []
  const paths: string[] = []
  const fetch: typeof globalThis.fetch = async (input, init) => {
    paths.push(`${init?.method} ${String(input)}`)
    if (init?.method !== 'PUT') {
      return get()
    }

    const body = JSON.parse(String(init.body))
    sent.push(body)

    return put(body)
  }
  const notifier = { error: vi.fn(), success: vi.fn() }
  const mediator = new Mediator([errorToastBehavior(notifier)])
  const bff = createApiClient({ fetch })
  registerWorkspaceSettings(mediator, { bff })
  const services = testServices({ mediator, notifier, getTenant: () => 'olive-oak' })
  const onSaved = vi.fn()
  const router = createMemoryRouter([
    {
      path: '/',
      element: (
        <>
          <Link to="/elsewhere">Leave</Link>
          <GeneralSettingsPage onSaved={onSaved} />
        </>
      ),
    },
    { path: '/elsewhere', element: <h1>Elsewhere</h1> },
  ])
  await renderWithServices(<RouterProvider router={router} />, services)
  await expect.element(page.getByLabelText('Workspace name')).toBeVisible()

  return { sent, paths, notifier, onSaved, services, router }
}

const name = () => page.getByLabelText('Workspace name')
const description = () => page.getByLabelText('Description')
const save = () => page.getByRole('button', { name: 'Save changes' })
const banner = () => page.getByText(/Someone else changed these settings/)
const loadLatest = () => page.getByRole('button', { name: 'Load latest' })
const leave = () => page.getByRole('link', { name: 'Leave' })
const popup = () => page.getByRole('dialog', { name: 'Leave without saving?' })
const elsewhere = () => page.getByRole('heading', { name: 'Elsewhere' })

function isUnloadStopped() {
  const event = new Event('beforeunload', { cancelable: true })
  window.dispatchEvent(event)

  return event.defaultPrevented
}

const unavailable = (element: ReturnType<typeof save>) =>
  expect.element(element).toHaveAttribute('aria-disabled', 'true')

test('General_Opened_ShowsTheWorkspaceWithItsWebAddressReadOnly', async () => {
  // Act
  await open()

  // Assert
  await expect.element(page.getByRole('heading', { name: 'General' })).toBeVisible()
  await expect.element(page.getByText(/so that your team knows/)).toBeVisible()
  await expect.element(name()).toHaveValue('Olive & Oak')
  await expect
    .element(name())
    .toHaveAccessibleDescription('Everyone in this workspace sees this name.')
  await expect.element(description()).toHaveValue('Orders and deliveries.')
  await expect.element(page.getByText(`${window.location.host}/workspaces/olive-oak`)).toBeVisible()
  await unavailable(save())
})

test('General_WithoutDescription_StartsEmptyAndUnchanged', async () => {
  // Act
  await open({ get: () => Response.json({ ...workspace, description: null }) })

  // Assert
  await expect.element(description()).toHaveValue('')
  await unavailable(save())
})

test('General_ChangedAndValid_CanBeSavedAndSaysSo', async () => {
  // Arrange
  const form = await open()
  await name().fill(' Olive Kitchen ')

  // Act
  await save().click()

  // Assert
  await expect.element(name()).toHaveValue('Olive Kitchen')
  await unavailable(save())
  await expect.element(save()).toHaveFocus()
  expect(form.sent).toEqual([
    { name: 'Olive Kitchen', description: 'Orders and deliveries.', eTag: workspace.eTag },
  ])
  expect(form.notifier.success).toHaveBeenCalledWith('Changes saved', undefined)
  expect(form.onSaved).toHaveBeenCalledOnce()
})

test('General_SavedTwice_SendsTheNewVersion', async () => {
  // Arrange
  const form = await open()
  await name().fill('First')
  await save().click()
  await unavailable(save())

  // Act
  await name().fill('Second')
  await save().click()

  // Assert
  await expect.poll(() => form.sent.map((body) => body.eTag)).toEqual([workspace.eTag, '7'])
})

test('General_OnlySpacesAdded_CannotBeSaved', async () => {
  // Arrange
  const form = await open()

  // Act
  await name().fill('Olive & Oak ')
  await save().click({ force: true })

  // Assert
  await expect.element(name()).toHaveValue('Olive & Oak ')
  await unavailable(save())
  expect(form.sent).toEqual([])
})

test('General_InvalidName_SaysWhyAndCannotBeSaved', async () => {
  // Arrange
  const form = await open()

  // Act
  await name().fill('')
  await save().click({ force: true })

  // Assert
  await expect.element(name()).toHaveAccessibleDescription(/Name is required\./)
  await unavailable(save())
  expect(form.sent).toEqual([])
})

test('General_ApiFieldErrors_ShowByTheirFields', async () => {
  // Arrange
  const errors = { name: ['Name is odd.'] }
  await open({ put: () => Response.json({ errors }, { status: 400 }) })
  await name().fill('Odd')

  // Act
  await save().click()

  // Assert
  await expect.element(name()).toHaveAccessibleDescription(/Name is odd\./)
})

test('General_WhileSaving_LocksTheForm', async () => {
  // Arrange
  await open({ put: () => new Promise<Response>(() => {}) })
  await name().fill('Olive Kitchen')

  // Act
  await save().click()

  // Assert
  await expect.element(name()).toBeDisabled()
  await expect.element(description()).toBeDisabled()
  await unavailable(page.getByRole('button', { name: 'Saving' }))
})

test('General_CancelledAfterFourSeconds_KeepsWhatWasTyped', async () => {
  // Arrange
  vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout', 'Date'] })
  const form = await open({ put: () => new Promise<Response>(() => {}) })
  await name().fill('Olive Kitchen')
  await save().click()
  await vi.advanceTimersByTimeAsync(4000)

  // Act
  await page.getByRole('button', { name: 'Cancel' }).click()
  await vi.advanceTimersByTimeAsync(500)
  vi.useRealTimers()

  // Assert
  await expect.element(name()).toHaveValue('Olive Kitchen')
  await expect.element(name()).toBeEnabled()
  expect(form.notifier.error).toHaveBeenCalledWith(expect.stringMatching(/may still have been/))
})

test('General_SomeoneElseChangedIt_SaysSoWithoutAToast', async () => {
  // Arrange
  const form = await open({ put: outdated })
  await name().fill('Mine')

  // Act
  await save().click()

  // Assert
  await expect.element(banner()).toBeVisible()
  await expect.element(name()).toHaveValue('Mine')
  await unavailable(save())
  expect(form.notifier.error).not.toHaveBeenCalled()
})

test('General_LoadLatest_KeepsWhatWasTypedAndTakesTheRest', async () => {
  // Arrange
  let stored = workspace
  const form = await open({
    get: () => Response.json(stored),
    put: (body) => (body.eTag === stored.eTag ? saving(body) : outdated()),
  })
  await name().fill('Mine')
  stored = theirs
  await save().click()

  // Act
  await loadLatest().click()

  // Assert
  await expect.element(banner()).not.toBeInTheDocument()
  await expect.element(name()).toHaveValue('Mine')
  await expect.element(description()).toHaveValue('Their words.')
  await save().click()
  await expect
    .poll(() => form.sent.at(-1))
    .toEqual({ name: 'Mine', description: 'Their words.', eTag: '2' })
})

test('General_LoadLatestFails_SaysSoAndKeepsTheForm', async () => {
  // Arrange
  let isDown = false
  const form = await open({
    get: () => (isDown ? Response.json({}, { status: 500 }) : Response.json(workspace)),
    put: outdated,
  })
  await name().fill('Mine')
  await save().click()
  isDown = true

  // Act
  await loadLatest().click()

  // Assert
  await expect.poll(() => form.notifier.error.mock.calls.length).toBe(1)
  await expect.element(banner()).toBeVisible()
  await expect.element(name()).toHaveValue('Mine')
})

test('General_RefreshedWhileUnchanged_ShowsTheLatest', async () => {
  // Arrange
  let stored = workspace
  const form = await open({ get: () => Response.json(stored) })
  stored = theirs

  // Act
  await form.services.queryClient.invalidateQueries()

  // Assert
  await expect.element(name()).toHaveValue('Olive Theirs')
})

test('General_RefreshedWhileChanged_StaysBasedOnTheOldVersion', async () => {
  // Arrange
  let stored = workspace
  const form = await open({ get: () => Response.json(stored) })
  await name().fill('Mine')
  stored = theirs

  // Act
  await form.services.queryClient.invalidateQueries()
  await save().click()

  // Assert
  await expect.poll(() => form.sent[0]?.eTag).toBe(workspace.eTag)
})

test('General_AccessRefusedOnRefresh_ShowsAccessDenied', async () => {
  // Arrange
  let isRefused = false
  const form = await open({
    get: () => (isRefused ? Response.json({}, { status: 403 }) : Response.json(workspace)),
  })
  isRefused = true

  // Act
  await form.services.queryClient.invalidateQueries()

  // Assert
  await expect.element(page.getByRole('heading', { name: 'Access denied' })).toBeVisible()
})

test('General_LeavingUnchanged_AsksNothing', async () => {
  // Arrange
  await open()
  expect(isUnloadStopped()).toBe(false)

  // Act
  await leave().click()

  // Assert
  await expect.element(elsewhere()).toBeVisible()
})

test('General_LeavingWithChanges_AsksAndStaysOnKeepEditing', async () => {
  // Arrange
  await open()
  await name().fill('Mine')
  expect(isUnloadStopped()).toBe(true)
  await leave().click()

  // Act
  await page.getByRole('button', { name: 'Keep editing' }).click()

  // Assert
  await expect.element(popup()).not.toBeInTheDocument()
  await expect.element(name()).toHaveValue('Mine')
})

test('General_LeavingWithChanges_GoesOnDiscard', async () => {
  // Arrange
  await open()
  await name().fill('Mine')
  await leave().click()
  await expect
    .element(popup())
    .toHaveAccessibleDescription('Your changes to this page will be lost.')

  // Act
  await page.getByRole('button', { name: 'Discard changes' }).click()

  // Assert
  await expect.element(elsewhere()).toBeVisible()
  expect(isUnloadStopped()).toBe(false)
})

test('General_OnAPhone_HasAFullWidthSaveButton', async () => {
  // Arrange
  await page.viewport(390, 844)

  // Act
  await open()

  // Assert
  const form = document.querySelector('form')
  expect(save().element().getBoundingClientRect().width).toBe(form?.getBoundingClientRect().width)
  await page.viewport(1024, 700)
})

test('GeneralSettingsPage_Saved_AsksAndSavesAtTheWorkspaceAddress', async () => {
  // Arrange
  const { paths, onSaved } = await open()
  await name().fill('Olive Grove')

  // Act
  await save().click()

  // Assert
  await expect.poll(() => onSaved.mock.calls.length).toBe(1)
  expect(paths).toEqual(['GET /bff/workspaces/olive-oak', 'PUT /bff/workspaces/olive-oak'])
})
