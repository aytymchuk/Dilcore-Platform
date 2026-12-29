import type { ReactNode } from 'react'
import { MemoryRouter } from 'react-router'
import { vi } from 'vitest'

import type { RegisterFeature } from '@/shared/di/services'
import { createApiClient } from '@/shared/http/apiClient'
import { errorToastBehavior } from '@/shared/mediator/errorToastBehavior'
import { Mediator } from '@/shared/mediator/mediator'

import { renderWithServices, testServices } from './services'

export function tenantBody(name: string, systemName: string, description: string | null = null) {
  return { id: `id-${systemName}`, name, systemName, description }
}

// Renders a tenant slice with its real handlers against a fake server.
export async function renderSlice(
  ui: ReactNode,
  register: RegisterFeature,
  respond: (path: string) => Response | Promise<Response>,
) {
  const fetch = vi.fn<typeof globalThis.fetch>(async (input) => respond(String(input)))
  const notifier = { error: vi.fn(), success: vi.fn() }
  const mediator = new Mediator([errorToastBehavior(notifier)])
  const api = createApiClient({ fetch, getTenant: () => undefined })
  register(mediator, { api, bff: api })
  const services = testServices({ mediator, notifier })
  const screen = await renderWithServices(<MemoryRouter>{ui}</MemoryRouter>, services)

  return { screen, fetch, notifier, services }
}
