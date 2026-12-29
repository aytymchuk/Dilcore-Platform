import { expect, test, vi } from 'vitest'
import { z } from 'zod'

import { defineCommand, defineQuery } from '@/shared/mediator/requestType'

import { createServices } from './createServices'

const ping = defineQuery<void, string>('test/ping')
const poke = defineCommand<void, string>('test/poke')

function jsonResponse(body: unknown) {
  return new Response(JSON.stringify(body), { headers: { 'Content-Type': 'application/json' } })
}

test('CreateServices_WithFeature_RegistersHandlersOverReplacedFetch', async () => {
  // Arrange
  const fetch = vi.fn(async () => jsonResponse('pong'))
  const services = createServices({
    fetch,
    getPath: () => '/workspaces/acme',
    features: [(mediator, { bff }) => mediator.register(ping, () => bff.get('/ping', z.string()))],
  })

  // Act
  const result = await services.mediator.send(ping, undefined)

  // Assert
  expect(result).toEqual({ ok: true, value: 'pong' })
  expect(services.getTenant()).toBe('acme')
  expect(fetch).toHaveBeenCalledWith('/bff/ping', expect.anything())
})

test('CreateServices_FailedRequest_NotifiesThroughReplacedNotifier', async () => {
  // Arrange
  const notifier = { error: vi.fn(), success: vi.fn() }
  const services = createServices({
    notifier,
    features: [
      (mediator) =>
        mediator.register(poke, async () => ({
          ok: false,
          errors: [{ code: 'X', message: 'Broken' }],
        })),
    ],
  })

  // Act
  await services.mediator.send(poke, undefined)

  // Assert
  expect(notifier.error).toHaveBeenCalledWith('Broken')
})

test('CreateServices_ByDefault_UsesTheBrowser', async () => {
  // Arrange
  const fetch = vi.spyOn(window, 'fetch').mockResolvedValue(jsonResponse('pong'))
  const services = createServices({
    features: [(mediator, { bff }) => mediator.register(ping, () => bff.get('/ping', z.string()))],
  })

  // Act
  const result = await services.mediator.send(ping, undefined)

  // Assert
  expect(result).toEqual({ ok: true, value: 'pong' })
  expect(services.getTenant()).toBeUndefined()
  expect(['light', 'dark']).toContain(services.systemTheme.current())
  fetch.mockRestore()
})

test('CreateServices_QueryWhileTheServerWakes_TriesAgain', async () => {
  // Arrange
  const fetch = vi.fn(async () => jsonResponse('pong'))
  fetch.mockResolvedValueOnce(new Response(null, { status: 503 }))
  const services = createServices({
    fetch,
    features: [(mediator, { bff }) => mediator.register(ping, () => bff.get('/ping', z.string()))],
  })

  // Act
  const result = await services.mediator.send(ping, undefined)

  // Assert
  expect(result).toEqual({ ok: true, value: 'pong' })
  expect(fetch).toHaveBeenCalledTimes(2)
})

test('CreateServices_RefusedInAWorkspace_MarksItsPermissionsForReload', async () => {
  // Arrange
  const fetch = vi.fn(async () => new Response(null, { status: 403 }))
  const services = createServices({
    fetch,
    getPath: () => '/workspaces/acme',
    features: [(mediator, { bff }) => mediator.register(ping, () => bff.get('/ping', z.string()))],
  })
  const acme = ['identity/getPermissions', 'acme', 'acme']
  const beta = ['identity/getPermissions', 'beta', 'beta']
  services.queryClient.setQueryData(acme, [])
  services.queryClient.setQueryData(beta, [])

  // Act
  await services.mediator.send(ping, undefined)

  // Assert
  expect(services.queryClient.getQueryState(acme)?.isInvalidated).toBe(true)
  expect(services.queryClient.getQueryState(beta)?.isInvalidated).toBe(false)
})
