import { createMemoryRouter, RouterProvider } from 'react-router'
import { vi } from 'vitest'
import { page } from 'vitest/browser'

import { createApiClient } from '@/shared/http/apiClient'
import { errorToastBehavior } from '@/shared/mediator/errorToastBehavior'
import { Mediator } from '@/shared/mediator/mediator'
import { renderWithServices, testServices } from '@/shared/testing/services'

import { EntityPage, registerEntity } from '.'
import type { Relationship } from './relationships'

// Entities and relationships that the tests of the relationships start from.
export function relationship(more: Partial<Relationship> = {}): Relationship {
  return {
    schemaName: 'billingCustomer',
    type: 'ManyToOne',
    entityId: 'c',
    entityName: 'Customer',
    name: 'Billing customer',
    description: 'Who receives the invoice',
    reverseSchemaName: 'ordersToPay',
    reverseName: 'Orders to pay',
    reverseDescription: 'Orders this customer pays for',
    leadsTo: null,
    ...more,
  }
}

export function sampleEntity(id: string, name: string, relationships: Relationship[] = []) {
  return {
    id,
    eTag: '7',
    schemaName: name.toLowerCase(),
    name,
    tags: [] as string[],
    baseOnly: false,
    fieldCount: 0,
    fields: [] as object[],
    relationships,
    connects: [] as string[],
    basedOn: null as null | { id: string; name: string },
    bases: [] as { id: string; name: string; fields: object[]; relationships: Relationship[] }[],
    basesIncomplete: false,
    derived: [] as { id: string; name: string; basedOnId?: string }[],
    derivedIncomplete: false,
  }
}

const bases = ['Customer', 'Delivery', 'Order', 'Person'].map((name) => ({
  id: name[0].toLowerCase(),
  name,
  fieldCount: 0,
}))

type Answer = Response | Promise<Response>

export type Server = {
  entities: Record<string, ReturnType<typeof sampleEntity>>
  // Answers a change. What it returns is sent as it is.
  change?: (method: string, body: Record<string, string>, server: Server) => Answer
  bases?: () => Answer
}

// An answer that the test gives when it wants to.
export function heldBack<T>() {
  let resolve: (value: T) => void = () => {}
  const promise = new Promise<T>((done) => (resolve = done))

  return { promise, resolve }
}

export function problem(status: number, errorCode: string, detail = 'Refused.') {
  return Response.json({ errorCode, detail }, { status })
}

function answerRead(server: Server, path: string) {
  if (path.endsWith('/entity-bases')) {
    return server.bases?.() ?? Response.json({ items: bases })
  }

  const found = server.entities[path.split('/').at(-1) as string]

  return found ? Response.json(found) : problem(404, 'NOT_FOUND')
}

type Options = {
  id?: string
  at?: string
  isViewOnly?: boolean
  server?: Partial<Server>
  relationships?: Relationship[]
}

function fakeServer({ relationships = [], server: more }: Options): Server {
  const entities = {
    o: sampleEntity('o', 'Order', relationships),
    c: sampleEntity('c', 'Customer'),
    d: sampleEntity('d', 'Delivery'),
    p: sampleEntity('p', 'Person'),
  }

  return { entities, ...more }
}

export async function openRelationships(options: Options = {}) {
  const { id = 'o', at = 'relationships', isViewOnly = false } = options
  const server = fakeServer(options)
  const fetch = vi.fn<typeof globalThis.fetch>(async (input, init) => {
    const method = init?.method ?? 'GET'
    if (method === 'GET') {
      return answerRead(server, String(input))
    }

    const body = init?.body ? JSON.parse(String(init.body)) : {}

    return server.change?.(method, body, server) ?? Response.json(server.entities.o)
  })
  const notifier = { error: vi.fn(), success: vi.fn() }
  const mediator = new Mediator([errorToastBehavior(notifier)])
  registerEntity(mediator, { bff: createApiClient({ fetch }) })
  const services = testServices({ mediator, notifier, getTenant: () => 'acme' })
  const onChanged = vi.fn()
  const element = (
    <EntityPage
      tenant="acme"
      listPath="/entities"
      isViewOnly={isViewOnly}
      onChanged={onChanged}
      onDeleted={vi.fn()}
    />
  )
  const router = createMemoryRouter([{ path: '/entities/:id/:section?', element }], {
    initialEntries: [`/entities/${id}/${at}`],
  })
  await renderWithServices(<RouterProvider router={router} />, services)
  const requests = (method: string) => fetch.mock.calls.filter(([, i]) => i?.method === method)
  const sent = (method: string) => JSON.parse(String(requests(method).at(-1)?.[1]?.body))
  const path = (method: string) => String(requests(method).at(-1)?.[0])
  const { queryClient } = services

  return { server, fetch, notifier, router, queryClient, onChanged, requests, sent, path }
}

export const button = (name: string) => page.getByRole('button', { name, exact: true })
export const heading = (name: string) => page.getByRole('heading', { name, exact: true })
export const text = (value: string) => page.getByText(value, { exact: true })
export const dialog = () => page.getByRole('dialog')
export const side = (title: string) => page.getByRole('group', { name: title })
export const input = (title: string, label: string) =>
  side(title).getByRole('textbox', { name: label, exact: true })
export const rule = (name: string) => page.getByRole('radio', { name, exact: true })

export async function pick(entity: string) {
  await page.getByRole('button', { name: /^Connect .+ with/ }).click()
  await button(entity).click()
}
