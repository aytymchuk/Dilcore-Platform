import { QueryClientProvider } from '@tanstack/react-query'
import type { ReactNode } from 'react'
import { vi } from 'vitest'
import { render } from 'vitest-browser-react'

import { createQueryClient } from '@/shared/data/queryClient'
import type { Services } from '@/shared/di/services'
import { ServicesProvider } from '@/shared/di/ServicesProvider'
import { createApiClient } from '@/shared/http/apiClient'
import { LoaderProvider } from '@/shared/loading/LoaderProvider'
import { Mediator } from '@/shared/mediator/mediator'
import type { Theme } from '@/shared/theme/themeStore'

export function fakeSystemTheme(initial: Theme = 'light') {
  let current = initial
  const listeners = new Set<() => void>()

  return {
    current: () => current,
    subscribe(listener: () => void) {
      listeners.add(listener)
      return () => void listeners.delete(listener)
    },
    change(theme: Theme) {
      current = theme
      listeners.forEach((listener) => listener())
    },
  }
}

export function testServices(overrides: Partial<Services> = {}): Services {
  let saved: Theme | undefined
  const collapsed = new Map<string, boolean>()

  return {
    api: createApiClient({ fetch: vi.fn(), getTenant: () => undefined }),
    mediator: new Mediator(),
    notifier: { error: vi.fn(), success: vi.fn() },
    login: { start: vi.fn(() => true) },
    queryClient: createQueryClient(),
    getTenant: () => undefined,
    themeStore: { load: () => saved, save: (theme) => void (saved = theme) },
    systemTheme: fakeSystemTheme(),
    reloadPage: vi.fn(),
    menuStore: {
      isCollapsed: (userId) => collapsed.get(userId) ?? false,
      setCollapsed: (userId, value) => void collapsed.set(userId, value),
    },
    ...overrides,
  }
}

export function renderWithServices(ui: ReactNode, services = testServices()) {
  return render(
    <ServicesProvider services={services}>
      <QueryClientProvider client={services.queryClient}>
        <LoaderProvider>{ui}</LoaderProvider>
      </QueryClientProvider>
    </ServicesProvider>,
  )
}
