import type { ReactNode } from 'react'
import { createMemoryRouter, RouterProvider } from 'react-router'
import { vi } from 'vitest'
import { page } from 'vitest/browser'

import { createApiClient } from '@/shared/http/apiClient'
import { Mediator } from '@/shared/mediator/mediator'
import { renderWithServices, testServices } from '@/shared/testing/services'

import { EntityList, registerEntities } from '.'

export function entity(name: string, overrides = {}) {
  return {
    id: `id-${name}`,
    schemaName: name.toLowerCase(),
    name,
    description: `About ${name}`,
    tags: [],
    fieldCount: 0,
    connectsTo: [],
    connects: [],
    baseOnly: false,
    baseFor: [],
    ...overrides,
  }
}

export function pageBody(
  items: unknown[],
  totalCount = items.length,
  hasEntities = totalCount > 0,
) {
  return Response.json({ items, totalCount, pageSize: 20, hasEntities })
}

export const create = <button type="button">Create entity</button>

type Options = {
  respond?: (path: string) => Response | Promise<Response>
  tags?: string[]
  at?: string
  isViewOnly?: boolean
  create?: ReactNode
}

export async function renderList(options: Options = {}) {
  const { respond = () => pageBody([entity('Customer')]), tags = [], at = '/' } = options
  const fetch = vi.fn<typeof globalThis.fetch>(async (input) => {
    const path = String(input)

    return path.endsWith('/entity-tags') ? Response.json({ tags }) : respond(path)
  })
  const mediator = new Mediator()
  registerEntities(mediator, { bff: createApiClient({ fetch }) })
  const services = testServices({ mediator, getTenant: () => 'acme' })
  const isViewOnly = options.isViewOnly ?? false
  const list = <EntityList tenant="acme" isViewOnly={isViewOnly} create={options.create} />
  const router = createMemoryRouter([{ path: '/', element: list }], { initialEntries: [at] })
  await renderWithServices(<RouterProvider router={router} />, services)

  return { fetch, router, services }
}

export const rows = () => page.getByRole('listitem')

export const link = (name: string) => page.getByRole('link', { name })

// The list requests only, in the order they went out.
export const asked = (fetch: ReturnType<typeof vi.fn>) =>
  fetch.mock.calls.map(([path]) => String(path)).filter((path) => path.includes('/entities?'))
