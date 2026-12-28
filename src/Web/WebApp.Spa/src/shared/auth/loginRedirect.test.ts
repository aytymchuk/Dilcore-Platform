import { expect, test, vi } from 'vitest'

import { createLoginRedirect } from './loginRedirect'

function setup(path = '/workspaces/acme?tab=1#top', storage = memoryStorage()) {
  const assign = vi.fn()
  let time = 1_000_000
  const create = () =>
    createLoginRedirect({
      assign,
      getPath: () => path,
      getStorage: () => storage,
      now: () => time,
    })

  return { assign, create, wait: (milliseconds: number) => void (time += milliseconds) }
}

function memoryStorage() {
  const values = new Map<string, string>()

  return {
    getItem: (key: string) => values.get(key) ?? null,
    setItem: (key: string, value: string) => void values.set(key, value),
  }
}

test('LoginRedirect_Start_GoesToLoginWithTheCurrentAddress', () => {
  // Arrange
  const { assign, create } = setup()

  // Act
  const started = create().start()

  // Assert
  expect(started).toBe(true)
  expect(assign).toHaveBeenCalledWith('/bff/login?returnUrl=%2Fworkspaces%2Facme%3Ftab%3D1%23top')
})

test('LoginRedirect_SeveralRequestsOnOnePage_NavigatesOnce', () => {
  // Arrange
  const { assign, create } = setup()
  const login = create()

  // Act
  const results = [login.start(), login.start()]

  // Assert
  expect(results).toEqual([true, true])
  expect(assign).toHaveBeenCalledTimes(1)
})

test('LoginRedirect_StillSignedOutRightAfterLogin_DoesNotRedirectAgain', () => {
  // Arrange
  const { assign, create, wait } = setup()
  create().start()
  wait(3_000)

  // Act: a new page load, as after returning from the identity provider.
  const started = create().start()

  // Assert
  expect(started).toBe(false)
  expect(assign).toHaveBeenCalledTimes(1)
})

test('LoginRedirect_SignedOutLongAfterLogin_RedirectsAgain', () => {
  // Arrange
  const { assign, create, wait } = setup()
  create().start()
  wait(60_000)

  // Act
  const started = create().start()

  // Assert
  expect(started).toBe(true)
  expect(assign).toHaveBeenCalledTimes(2)
})

test('LoginRedirect_WithoutStorage_StillRedirects', () => {
  // Arrange
  const assign = vi.fn()
  const login = createLoginRedirect({
    assign,
    getPath: () => '/',
    getStorage: () => {
      throw new Error('blocked')
    },
    now: () => 0,
  })

  // Act
  const started = login.start()

  // Assert
  expect(started).toBe(true)
  expect(assign).toHaveBeenCalledWith('/bff/login?returnUrl=%2F')
})
